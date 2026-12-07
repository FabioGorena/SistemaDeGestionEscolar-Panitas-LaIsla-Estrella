using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Calificaciones;

public record FilaNota(int IdInscripcion, string Estudiante, string Rude, decimal? Nota, string? Observacion, string? Estado);
public record GrillaNotas(string Periodo, DateOnly Fin, bool Cerrado, List<FilaNota> Estudiantes);
public record ResultadoRegistro(int Registradas, bool RequiereAutorizacion);
public record TareaCalificable(int Id, string Titulo, string Curso);
public record GrillaTarea(TareaCalificable Tarea, List<ItemSeleccion> Periodos, int? IdPeriodo,
    bool PeriodoCerrado, List<FilaNota> Estudiantes);

public class RegistroCalificacionesService(
    GestionEscolarContext db,
    ContextoAcademicoService contexto,
    AuditoriaService auditoria,
    NotificacionService notificaciones,
    IReloj reloj)
{
    public const string PrefijoAlta = "Alta:";

    public Task<List<ItemSeleccion>> TiposAsync(CancellationToken ct) =>
        db.TiposEvaluacion.AsNoTracking().OrderBy(t => t.Nombre)
            .Select(t => new ItemSeleccion(t.IdTipoEvaluacion, t.Nombre + " · " + t.Ponderacion + "%")).ToListAsync(ct);

    public async Task<GrillaNotas> ConsultarAsync(int persona, int asignacion, int periodo, int tipo, string? descripcion,
        CancellationToken ct)
    {
        var propia = await contexto.AsignacionPropiaAsync(persona, asignacion, ct);
        var seleccionado = await PeriodoAsync(propia, periodo, ct);
        var inscritos = await contexto.InscritosActivosAsync(propia.IdParalelo, propia.IdGestion, ct);
        var previas = new List<Calificacion>();
        if (tipo > 0 && !string.IsNullOrWhiteSpace(descripcion))
            previas = await Evaluacion(asignacion, periodo, tipo, descripcion.Trim()).OrderByDescending(c => c.IdCalificacion).ToListAsync(ct);
        return new GrillaNotas(seleccionado.Nombre, seleccionado.FechaFin, seleccionado.Estado == "Cerrado",
            inscritos.Select(i =>
            {
                var nota = previas.FirstOrDefault(c => c.IdInscripcion == i.IdInscripcion);
                return new FilaNota(i.IdInscripcion, i.Estudiante.Persona.ApellidosNombres, i.Estudiante.CodigoRude,
                    nota?.Nota, nota?.Observacion, nota?.Estado);
            }).ToList());
    }

    public async Task<ResultadoRegistro> GuardarAsync(int usuario, int persona, int asignacion, int periodo, int tipo,
        string? descripcion, IReadOnlyDictionary<int, string?> entradas, IReadOnlyDictionary<int, string?> observaciones,
        string? ip, CancellationToken ct)
    {
        var titulo = (descripcion ?? "").Trim();
        if (titulo.Length is < 1 or > 150)
            throw new ErrorNegocio("Ingrese una descripción de 1 a 150 caracteres.");

        var propia = await contexto.AsignacionPropiaAsync(persona, asignacion, ct);
        var inscritos = await contexto.InscritosActivosAsync(propia.IdParalelo, propia.IdGestion, ct);
        var notas = ValidarNotas(inscritos, entradas, observaciones);
        if (!await db.TiposEvaluacion.AnyAsync(t => t.IdTipoEvaluacion == tipo, ct))
            throw new ErrorNegocio("Seleccione un tipo de evaluación válido.");

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var recurso = $"Calificaciones:{asignacion}:{periodo}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @resultado int;
            EXEC @resultado = sys.sp_getapplock @Resource = {recurso}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @resultado < 0 THROW 50001, 'No se pudo bloquear la grilla de notas.', 1;
            """, ct);

        var seleccionado = await PeriodoAsync(propia, periodo, ct);
        var cerrado = seleccionado.Estado == "Cerrado";
        var ids = notas.Keys.ToArray();
        var previas = await Evaluacion(asignacion, periodo, tipo, titulo).Where(c => ids.Contains(c.IdInscripcion)).ToListAsync(ct);
        if (previas.Any(c => c.Nota != notas[c.IdInscripcion]))
            throw new ErrorNegocio("Ya hay notas para esta evaluación. Use Modificar calificación para corregirlas.");

        var registradas = previas.Select(c => c.IdInscripcion).ToHashSet();
        var nuevas = notas.Where(n => !registradas.Contains(n.Key)).Select(n => new Calificacion
        {
            IdAsignacionDocente = asignacion, IdPeriodo = periodo, IdInscripcion = n.Key, IdTipoEvaluacion = tipo,
            Descripcion = titulo, Nota = n.Value, Estado = cerrado ? "Borrador" : "Publicada", FechaRegistro = reloj.Ahora,
            Observacion = observaciones.GetValueOrDefault(n.Key)?.Trim()
        }).ToList();

        var resultado = await RegistrarNuevasAsync(usuario, propia, seleccionado, titulo, nuevas, ip, ct);
        await transaccion.CommitAsync(ct);
        return resultado;
    }

    public async Task<List<TareaCalificable>> TareasDelProfesorAsync(int persona, CancellationToken ct)
    {
        var propias = await contexto.AsignacionesDelDocenteAsync(persona, ct);
        var porId = propias.ToDictionary(a => a.IdAsignacionDocente);
        var ids = porId.Keys.ToArray();
        var tareas = await db.Tareas.AsNoTracking().Where(t => ids.Contains(t.IdAsignacionDocente)
                && t.EsCalificada && (t.Estado == "Publicada" || t.Estado == "Cerrada"))
            .OrderByDescending(t => t.FechaEntrega).ThenByDescending(t => t.IdTarea)
            .Select(t => new { t.IdTarea, t.Titulo, t.IdAsignacionDocente }).ToListAsync(ct);
        return tareas.Select(t => new TareaCalificable(t.IdTarea, t.Titulo, porId[t.IdAsignacionDocente].Etiqueta)).ToList();
    }

    public async Task<GrillaTarea> ConsultarTareaAsync(int persona, int idTarea, int? idPeriodo, CancellationToken ct)
    {
        var tarea = await db.Tareas.AsNoTracking().SingleOrDefaultAsync(t => t.IdTarea == idTarea, ct);
        var propia = await AsignacionCalificableAsync(persona, tarea, ct);
        var periodos = await db.Periodos.AsNoTracking().Where(p => p.IdGestion == propia.IdGestion)
            .OrderByDescending(p => p.Numero).ToListAsync(ct);
        var inscritos = await contexto.InscritosActivosAsync(propia.IdParalelo, propia.IdGestion, ct);
        var calificaciones = await db.EntregasTareas.AsNoTracking()
            .Where(e => e.IdTarea == idTarea && e.IdCalificacion != null)
            .Select(e => new { e.IdInscripcion, Nota = e.Calificacion! }).ToDictionaryAsync(e => e.IdInscripcion, e => e.Nota, ct);

        var fechaLimite = DateOnly.FromDateTime(tarea!.FechaEntrega);
        var periodo = idPeriodo is int id
            ? periodos.SingleOrDefault(p => p.IdPeriodo == id) ?? throw new ErrorNegocio("El periodo no pertenece a la gestión de la tarea.")
            : periodos.FirstOrDefault(p => calificaciones.Values.Any(c => c.IdPeriodo == p.IdPeriodo))
                ?? periodos.FirstOrDefault(p => p.FechaInicio <= fechaLimite && p.FechaFin >= fechaLimite)
                ?? periodos.FirstOrDefault();

        return new GrillaTarea(new TareaCalificable(tarea.IdTarea, tarea.Titulo, propia.Etiqueta),
            periodos.Select(p => new ItemSeleccion(p.IdPeriodo, p.Nombre + (p.Estado == "Cerrado" ? " (cerrado)" : ""))).ToList(),
            periodo?.IdPeriodo, periodo?.Estado == "Cerrado", inscritos.Select(i =>
            {
                var nota = calificaciones.GetValueOrDefault(i.IdInscripcion);
                var estado = nota is not null && nota.IdPeriodo != periodo?.IdPeriodo
                    ? "Registrada en otro periodo" : nota?.Estado;
                return new FilaNota(i.IdInscripcion, i.Estudiante.Persona.ApellidosNombres, i.Estudiante.CodigoRude,
                    nota?.Nota, nota?.Observacion, estado);
            }).ToList());
    }

    public async Task<ResultadoRegistro> GuardarTareaAsync(int usuario, int persona, int idTarea, int idPeriodo,
        IReadOnlyDictionary<int, string?> entradas, IReadOnlyDictionary<int, string?> observaciones, string? ip,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        // El bloqueo cubre todos los periodos y también serializa los cambios sobre la tarea.
        var tarea = await db.Tareas.FromSqlInterpolated($"""
            SELECT * FROM dbo.Tarea WITH (UPDLOCK, HOLDLOCK) WHERE idTarea = {idTarea}
            """).SingleOrDefaultAsync(ct);
        var propia = await AsignacionCalificableAsync(persona, tarea, ct);
        var periodo = await PeriodoAsync(propia, idPeriodo, ct);
        var inscritos = await contexto.InscritosActivosAsync(propia.IdParalelo, propia.IdGestion, ct);
        var notas = ValidarNotas(inscritos, entradas, observaciones);
        var tipo = await db.TiposEvaluacion.AsNoTracking().Where(t => t.Nombre == "Tarea")
            .Select(t => (int?)t.IdTipoEvaluacion).SingleOrDefaultAsync(ct)
            ?? throw new ErrorNegocio("Falta el tipo de evaluación Tarea.");
        var entregas = await db.EntregasTareas.Include(e => e.Calificacion)
            .Where(e => e.IdTarea == idTarea).ToDictionaryAsync(e => e.IdInscripcion, ct);

        var titulo = Formato.Recortar($"Tarea #{idTarea}: {tarea!.Titulo}", 150);
        var nuevas = new List<Calificacion>();
        foreach (var (idInscripcion, valor) in notas)
        {
            if (!entregas.TryGetValue(idInscripcion, out var entrega))
            {
                entrega = new EntregaTarea { IdTarea = idTarea, IdInscripcion = idInscripcion, EstadoEntrega = "Pendiente" };
                db.EntregasTareas.Add(entrega);
            }
            if (entrega.Calificacion is { } previa)
            {
                if (previa.IdPeriodo != idPeriodo)
                    throw new ErrorNegocio("Una de las notas ya está registrada en otro periodo.");
                if (previa.Nota != valor)
                    throw new ErrorNegocio("Ya hay una nota para esta tarea. Use Modificar calificación para corregirla.");
                continue;
            }

            var nota = new Calificacion
            {
                IdAsignacionDocente = propia.IdAsignacionDocente, IdPeriodo = idPeriodo, IdInscripcion = idInscripcion,
                IdTipoEvaluacion = tipo, Descripcion = titulo, Nota = valor, FechaRegistro = reloj.Ahora,
                Estado = periodo.Estado == "Cerrado" ? "Borrador" : "Publicada",
                Observacion = observaciones.GetValueOrDefault(idInscripcion)?.Trim()
            };
            entrega.Calificacion = nota;
            nuevas.Add(nota);
        }

        var resultado = await RegistrarNuevasAsync(usuario, propia, periodo, titulo, nuevas, ip, ct);
        await transaccion.CommitAsync(ct);
        return resultado;
    }

    private async Task<AsignacionInfo> AsignacionCalificableAsync(int persona, Tarea? tarea, CancellationToken ct)
    {
        if (tarea is null || !tarea.EsCalificada || tarea.Estado is not ("Publicada" or "Cerrada"))
            throw new ErrorNegocio("La tarea no está disponible para calificar.");
        return await contexto.AsignacionPropiaAsync(persona, tarea.IdAsignacionDocente, ct);
    }

    private static Dictionary<int, int> ValidarNotas(List<Inscripcion> inscritos,
        IReadOnlyDictionary<int, string?> entradas, IReadOnlyDictionary<int, string?> observaciones)
    {
        var idsInscritos = inscritos.Select(i => i.IdInscripcion).ToHashSet();
        if (entradas.Keys.Concat(observaciones.Keys).Any(id => !idsInscritos.Contains(id)))
            throw new ErrorNegocio("La grilla contiene estudiantes que no pertenecen al curso.");
        if (observaciones.Values.Any(o => o?.Trim().Length > 300))
            throw new ErrorNegocio("Las observaciones admiten hasta 300 caracteres.");
        var notas = entradas.Where(e => !string.IsNullOrWhiteSpace(e.Value))
            .ToDictionary(e => e.Key, e => NotaEntera.Validar(e.Value));
        if (notas.Count == 0) throw new ErrorNegocio("Ingrese al menos una nota.");
        return notas;
    }

    private async Task<ResultadoRegistro> RegistrarNuevasAsync(int usuario, AsignacionInfo propia, Periodo seleccionado,
        string titulo, List<Calificacion> nuevas, string? ip, CancellationToken ct)
    {
        var cerrado = seleccionado.Estado == "Cerrado";
        if (nuevas.Count == 0) return new ResultadoRegistro(0, cerrado);

        db.Calificaciones.AddRange(nuevas);
        await db.SaveChangesAsync(ct);
        foreach (var nota in nuevas)
        {
            auditoria.Registrar(usuario, "Crear", "Calificacion", nota.IdCalificacion, "nota",
                valorNuevo: Formato.Nota(nota.Nota), motivo: $"Registro de calificación. IP: {ip ?? "sin dato"}");
        }
        if (cerrado)
        {
            var solicitudes = nuevas.Select(nota => new SolicitudAutorizacion
            {
                IdUsuarioSolicitante = usuario, IdCalificacion = nota.IdCalificacion, Tipo = "ModificarNota",
                Motivo = "Registro de calificación en periodo cerrado.", ValorPropuesto = PrefijoAlta + Formato.Nota(nota.Nota),
                Estado = "Pendiente", FechaSolicitud = reloj.Ahora
            }).ToList();
            db.Solicitudes.AddRange(solicitudes);
            await db.SaveChangesAsync(ct);
            await notificaciones.NotificarDirectoresAsync("SolicitudModificacionNota", "Registro de calificaciones",
                $"{propia.Etiqueta}: {nuevas.Count} notas de {titulo} esperan autorización en {seleccionado.Nombre}.",
                "SolicitudAutorizacion", solicitudes[0].IdSolicitud, ct);
        }
        await db.SaveChangesAsync(ct);
        return new ResultadoRegistro(nuevas.Count, cerrado);
    }

    private IQueryable<Calificacion> Evaluacion(int asignacion, int periodo, int tipo, string titulo) =>
        db.Calificaciones.AsNoTracking().Where(c => c.IdAsignacionDocente == asignacion && c.IdPeriodo == periodo
            && c.IdTipoEvaluacion == tipo && c.Descripcion == titulo);

    private async Task<Periodo> PeriodoAsync(AsignacionInfo asignacion, int periodo, CancellationToken ct) =>
        await db.Periodos.AsNoTracking().SingleOrDefaultAsync(p => p.IdPeriodo == periodo && p.IdGestion == asignacion.IdGestion, ct)
            ?? throw new ErrorNegocio("El periodo no pertenece a la gestión de la asignación.");
}
