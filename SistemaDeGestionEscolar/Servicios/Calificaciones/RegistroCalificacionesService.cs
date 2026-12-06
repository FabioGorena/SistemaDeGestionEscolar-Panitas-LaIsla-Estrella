using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Calificaciones;

public record FilaNota(int IdInscripcion, string Estudiante, string Rude, decimal? Nota, string? Observacion, string? Estado);
public record GrillaNotas(string Periodo, DateOnly Fin, bool Cerrado, List<FilaNota> Estudiantes);
public record ResultadoRegistro(int Registradas, bool RequiereAutorizacion);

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
        var idsInscritos = inscritos.Select(i => i.IdInscripcion).ToHashSet();
        if (entradas.Keys.Concat(observaciones.Keys).Any(id => !idsInscritos.Contains(id)))
            throw new ErrorNegocio("La grilla contiene estudiantes que no pertenecen al curso.");
        if (observaciones.Values.Any(o => o?.Trim().Length > 300))
            throw new ErrorNegocio("Las observaciones admiten hasta 300 caracteres.");
        var notas = entradas.Where(e => !string.IsNullOrWhiteSpace(e.Value))
            .ToDictionary(e => e.Key, e => NotaEntera.Validar(e.Value));
        if (notas.Count == 0) throw new ErrorNegocio("Ingrese al menos una nota.");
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

        db.Calificaciones.AddRange(nuevas);
        await db.SaveChangesAsync(ct);
        foreach (var nota in nuevas)
        {
            auditoria.Registrar(usuario, "Crear", "Calificacion", nota.IdCalificacion, "nota",
                valorNuevo: Formato.Nota(nota.Nota), motivo: $"Registro de calificación. IP: {ip ?? "sin dato"}");
        }
        if (cerrado && nuevas.Count > 0)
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
        await transaccion.CommitAsync(ct);
        return new ResultadoRegistro(nuevas.Count, cerrado);
    }

    private IQueryable<Calificacion> Evaluacion(int asignacion, int periodo, int tipo, string titulo) =>
        db.Calificaciones.AsNoTracking().Where(c => c.IdAsignacionDocente == asignacion && c.IdPeriodo == periodo
            && c.IdTipoEvaluacion == tipo && c.Descripcion == titulo);

    private async Task<Periodo> PeriodoAsync(AsignacionInfo asignacion, int periodo, CancellationToken ct) =>
        await db.Periodos.AsNoTracking().SingleOrDefaultAsync(p => p.IdPeriodo == periodo && p.IdGestion == asignacion.IdGestion, ct)
            ?? throw new ErrorNegocio("El periodo no pertenece a la gestión de la asignación.");
}
