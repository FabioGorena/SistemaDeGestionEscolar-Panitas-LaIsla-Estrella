using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Calificaciones;

public record CambioNota(DateTime FechaHora, string Usuario, string? Anterior, string? Nuevo, string? Motivo);

public record CalificacionVista(int IdCalificacion, decimal Nota, string Tipo, string Descripcion, string Estado,
    string RegistradaPor, bool DeOtroDocente, bool SolicitudPendiente, IReadOnlyList<CambioNota> Historial);

public record DetalleNotasEstudiante(AsignacionInfo Asignacion, int IdPeriodo, string Periodo, bool PeriodoCerrado,
    int IdInscripcion, string Estudiante, decimal? Promedio, IReadOnlyList<CalificacionVista> Calificaciones);

public record ResultadoModificacion(bool Aplicada, string Estudiante, string Materia, decimal NotaAnterior,
    decimal NotaNueva, decimal? PromedioNuevo, int? IdSolicitud);

public record ItemSeleccion(int Id, string Texto);
public record NotaListado(int Id, int IdInscripcion, string Estudiante, string Evaluacion, decimal Nota, bool Cerrado);

/// <summary>UC2 - Modificar calificación.</summary>
public class ModificacionCalificacionService(
    GestionEscolarContext db,
    ContextoAcademicoService contexto,
    AuditoriaService auditoria,
    NotificacionService notificaciones,
    IReloj reloj)
{
    public const int LongitudMinimaMotivo = 10;
    public const int LongitudMaximaMotivo = 300;

    // ---------- Consultas para los pasos 2-4 ----------

    public async Task<List<ItemSeleccion>> ListarPeriodosAsync(CancellationToken ct = default)
    {
        var gestion = await contexto.GestionVigenteAsync(ct);
        return await db.Periodos.AsNoTracking().Where(p => p.IdGestion == gestion.IdGestion).OrderBy(p => p.Numero)
            .Select(p => new ItemSeleccion(p.IdPeriodo, p.Nombre + (p.Estado == "Cerrado" ? " (cerrado)" : "")))
            .ToListAsync(ct);
    }

    public async Task<List<ItemSeleccion>> ListarEstudiantesAsync(int idPersona, int idAsignacion, CancellationToken ct = default)
    {
        var asignacion = await contexto.AsignacionPropiaAsync(idPersona, idAsignacion, ct);
        var inscritos = await contexto.InscritosActivosAsync(asignacion.IdParalelo, asignacion.IdGestion, ct);
        return inscritos.Select(i => new ItemSeleccion(i.IdInscripcion, i.Estudiante.Persona.ApellidosNombres)).ToList();
    }

    public async Task<List<NotaListado>> BuscarAsync(int persona, int idAsignacion, int idPeriodo, string? estudiante,
        string? evaluacion, CancellationToken ct)
    {
        var asignacion = await contexto.AsignacionPropiaAsync(persona, idAsignacion, ct);
        var periodo = await db.Periodos.AsNoTracking().SingleOrDefaultAsync(p => p.IdPeriodo == idPeriodo
            && p.IdGestion == asignacion.IdGestion, ct)
            ?? throw new ErrorNegocio("El periodo no corresponde a la asignación.");
        var notas = db.Calificaciones.AsNoTracking().Where(c => c.IdPeriodo == idPeriodo
            && c.AsignacionDocente.IdMateria == asignacion.IdMateria && c.AsignacionDocente.IdParalelo == asignacion.IdParalelo
            && c.AsignacionDocente.IdGestion == asignacion.IdGestion && c.Inscripcion.Estado == "Activa");
        if (estudiante?.Trim() is { Length: > 0 } texto)
            notas = notas.Where(c => (c.Inscripcion.Estudiante.Persona.Apellidos + " " + c.Inscripcion.Estudiante.Persona.Nombres).Contains(texto)
                || (c.Inscripcion.Estudiante.Persona.Nombres + " " + c.Inscripcion.Estudiante.Persona.Apellidos).Contains(texto)
                || c.Inscripcion.Estudiante.Persona.Ci.Contains(texto));
        if (evaluacion?.Trim() is { Length: > 0 } nombre)
            notas = notas.Where(c => c.Descripcion.Contains(nombre));
        return await notas.OrderBy(c => c.Inscripcion.Estudiante.Persona.Apellidos)
            .ThenBy(c => c.Inscripcion.Estudiante.Persona.Nombres).ThenByDescending(c => c.FechaRegistro)
            .Select(c => new NotaListado(c.IdCalificacion, c.IdInscripcion,
                c.Inscripcion.Estudiante.Persona.Apellidos + ", " + c.Inscripcion.Estudiante.Persona.Nombres,
                c.Descripcion, c.Nota, periodo.Estado == "Cerrado")).ToListAsync(ct);
    }

    /// <summary>Notas del estudiante en la materia y periodo, con historial y promedio actual.</summary>
    public async Task<DetalleNotasEstudiante> ConsultarAsync(int idPersona, int idAsignacion, int idPeriodo, int idInscripcion,
        CancellationToken ct = default)
    {
        var asignacion = await contexto.AsignacionPropiaAsync(idPersona, idAsignacion, ct);
        var periodo = await db.Periodos.AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdPeriodo == idPeriodo && p.IdGestion == asignacion.IdGestion, ct)
            ?? throw new ErrorNegocio("El periodo seleccionado no pertenece a la gestión vigente.");
        var inscripcion = await db.Inscripciones.AsNoTracking().Include(i => i.Estudiante).ThenInclude(e => e.Persona)
            .FirstOrDefaultAsync(i => i.IdInscripcion == idInscripcion && i.IdParalelo == asignacion.IdParalelo
                                      && i.IdGestion == asignacion.IdGestion && i.Estado == "Activa", ct)
            ?? throw new ErrorNegocio("El estudiante no está inscrito en ese curso.");

        var filas = await db.Calificaciones.AsNoTracking()
            .Where(c => c.IdInscripcion == idInscripcion && c.IdPeriodo == idPeriodo
                        && c.AsignacionDocente.IdMateria == asignacion.IdMateria
                        && c.AsignacionDocente.IdParalelo == asignacion.IdParalelo
                        && c.AsignacionDocente.IdGestion == asignacion.IdGestion)
            .OrderBy(c => c.FechaRegistro).ThenBy(c => c.IdCalificacion)
            .Select(c => new
            {
                c.IdCalificacion, c.Nota, Tipo = c.TipoEvaluacion.Nombre, c.Descripcion, c.Estado,
                c.AsignacionDocente.IdDocente,
                Docente = c.AsignacionDocente.Docente.Persona.Nombres + " " + c.AsignacionDocente.Docente.Persona.Apellidos
            }).ToListAsync(ct);

        var ids = filas.Select(f => f.IdCalificacion).ToList();
        var cambios = await db.Auditorias.AsNoTracking()
            .Where(a => a.Entidad == "Calificacion" && a.Campo == "nota" && ids.Contains(a.IdRegistro))
            .OrderBy(a => a.FechaHora).ThenBy(a => a.IdAuditoria)
            .Select(a => new
            {
                a.IdRegistro, a.FechaHora, a.ValorAnterior, a.ValorNuevo, a.Motivo,
                Usuario = a.Usuario.Persona != null ? a.Usuario.Persona.Nombres + " " + a.Usuario.Persona.Apellidos : a.Usuario.NombreUsuario
            }).ToListAsync(ct);
        var pendientes = await db.Solicitudes.AsNoTracking()
            .Where(s => s.Tipo == "ModificarNota" && s.Estado == "Pendiente" && s.IdCalificacion != null && ids.Contains(s.IdCalificacion.Value))
            .Select(s => s.IdCalificacion!.Value).ToListAsync(ct);

        var promedio = await db.PromediosMateriaPeriodo.AsNoTracking()
            .Where(p => p.IdInscripcion == idInscripcion && p.IdMateria == asignacion.IdMateria && p.IdPeriodo == idPeriodo)
            .Select(p => p.Promedio).FirstOrDefaultAsync(ct);

        var vistas = filas.Select(f => new CalificacionVista(f.IdCalificacion, f.Nota, f.Tipo, f.Descripcion, f.Estado,
            f.Docente, f.IdDocente != idPersona, pendientes.Contains(f.IdCalificacion),
            cambios.Where(c => c.IdRegistro == f.IdCalificacion)
                .Select(c => new CambioNota(c.FechaHora, c.Usuario, c.ValorAnterior, c.ValorNuevo, c.Motivo)).ToList())).ToList();

        return new DetalleNotasEstudiante(asignacion, periodo.IdPeriodo, periodo.Nombre, periodo.Estado == "Cerrado",
            idInscripcion, inscripcion.Estudiante.Persona.ApellidosNombres, promedio, vistas);
    }

    // ---------- Pasos 5-9: modificar (periodo abierto) o solicitar (periodo cerrado) ----------

    /// <summary>Periodo abierto: actualiza la nota y registra el historial en una sola transacción.</summary>
    public async Task<ResultadoModificacion> ModificarAsync(int idUsuario, int idPersona, int idCalificacion,
        string? notaTexto, string? motivo, CancellationToken ct = default)
    {
        var (cal, nota, motivoLimpio) = await PrepararAsync(idPersona, idCalificacion, notaTexto, motivo, ct);
        if (cal.Periodo.Estado == "Cerrado")
            throw new ErrorNegocio("El periodo está cerrado: el cambio requiere la autorización del Director. Envíe una solicitud.");

        var anterior = cal.Nota;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        AplicarNota(cal, nota, idUsuario, motivoLimpio);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await ResultadoAsync(cal, anterior, nota, aplicada: true, idSolicitud: null, ct);
    }

    /// <summary>Periodo cerrado: crea la solicitud al Director; la nota no cambia hasta que se apruebe.</summary>
    public async Task<ResultadoModificacion> SolicitarAsync(int idUsuario, int idPersona, int idCalificacion,
        string? notaTexto, string? motivo, CancellationToken ct = default)
    {
        var (cal, nota, motivoLimpio) = await PrepararAsync(idPersona, idCalificacion, notaTexto, motivo, ct);
        if (cal.Periodo.Estado != "Cerrado")
            throw new ErrorNegocio("El periodo está abierto: la nota se modifica directamente, sin autorización.");
        if (await db.Solicitudes.AnyAsync(s => s.IdCalificacion == idCalificacion && s.Tipo == "ModificarNota" && s.Estado == "Pendiente", ct))
            throw new ErrorNegocio("Ya existe una solicitud pendiente para esta calificación. Espere la respuesta del Director.");

        var profesor = await contexto.NombreDeUsuarioAsync(idUsuario, ct);
        var estudiante = cal.Inscripcion.Estudiante.Persona.NombreCompleto;
        var materia = cal.AsignacionDocente.Materia.Nombre;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var solicitud = new SolicitudAutorizacion
        {
            IdUsuarioSolicitante = idUsuario,
            IdCalificacion = idCalificacion,
            Tipo = "ModificarNota",
            Motivo = motivoLimpio,
            ValorPropuesto = Formato.Nota(nota),
            Estado = "Pendiente",
            FechaSolicitud = reloj.Ahora
        };
        db.Solicitudes.Add(solicitud);
        await db.SaveChangesAsync(ct);

        await notificaciones.NotificarDirectoresAsync("SolicitudModificacionNota",
            "Solicitud de modificación de nota",
            $"{profesor} solicita cambiar la nota de {estudiante} en {materia} ({cal.Periodo.Nombre}, periodo cerrado) " +
            $"de {Formato.Nota(cal.Nota)} a {Formato.Nota(nota)}. Motivo: {motivoLimpio}",
            "SolicitudAutorizacion", solicitud.IdSolicitud, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new ResultadoModificacion(false, estudiante, materia, cal.Nota, nota, null, solicitud.IdSolicitud);
    }

    /// <summary>
    /// Cambia la nota e inserta el registro de historial (Auditoria). No guarda: el llamador confirma la transacción.
    /// También lo usa la aprobación del Director.
    /// </summary>
    public void AplicarNota(Calificacion cal, decimal notaNueva, int idUsuario, string motivo)
    {
        var anterior = cal.Nota;
        cal.Nota = notaNueva;
        auditoria.Registrar(idUsuario, "Modificar", "Calificacion", cal.IdCalificacion, "nota",
            Formato.Nota(anterior), Formato.Nota(notaNueva), motivo);
    }

    // ---------- Validaciones ----------

    private async Task<(Calificacion Cal, decimal Nota, string Motivo)> PrepararAsync(int idPersona, int idCalificacion,
        string? notaTexto, string? motivo, CancellationToken ct)
    {
        var nota = NotaEntera.Validar(notaTexto);

        var motivoLimpio = (motivo ?? string.Empty).Trim();
        if (motivoLimpio.Length == 0)
            throw new ErrorNegocio("El motivo del cambio es obligatorio.");
        if (motivoLimpio.Length < LongitudMinimaMotivo)
            throw new ErrorNegocio($"El motivo debe tener al menos {LongitudMinimaMotivo} caracteres.");
        if (motivoLimpio.Length > LongitudMaximaMotivo)
            throw new ErrorNegocio($"El motivo no puede superar los {LongitudMaximaMotivo} caracteres.");

        var cal = await db.Calificaciones
            .Include(c => c.Periodo)
            .Include(c => c.AsignacionDocente).ThenInclude(a => a.Materia)
            .Include(c => c.Inscripcion).ThenInclude(i => i.Estudiante).ThenInclude(e => e.Persona)
            .FirstOrDefaultAsync(c => c.IdCalificacion == idCalificacion, ct)
            ?? throw new ErrorNegocio("La calificación no existe.");

        // Seguridad: el profesor debe dictar la misma materia y paralelo en esa gestión (asignación vigente suya).
        var a = cal.AsignacionDocente;
        var dicta = await db.AsignacionesDocentes.AnyAsync(x => x.IdDocente == idPersona && x.Estado == "Vigente"
            && x.IdMateria == a.IdMateria && x.IdParalelo == a.IdParalelo && x.IdGestion == a.IdGestion, ct);
        if (!dicta) throw new ErrorNegocio("Solo puede modificar calificaciones de las materias que dicta.");
        if (cal.Estado == "Borrador" && await db.Solicitudes.AnyAsync(s => s.IdCalificacion == idCalificacion
            && s.Tipo == "ModificarNota" && s.ValorPropuesto != null
            && s.ValorPropuesto.StartsWith(RegistroCalificacionesService.PrefijoAlta), ct))
            throw new ErrorNegocio("Esta nota pertenece a una solicitud de registro y todavía no se ha publicado.");

        if (nota == cal.Nota) throw new ErrorNegocio("La nueva nota es igual a la nota actual.");
        return (cal, nota, motivoLimpio);
    }

    private async Task<ResultadoModificacion> ResultadoAsync(Calificacion cal, decimal anterior, decimal nueva,
        bool aplicada, int? idSolicitud, CancellationToken ct)
    {
        var promedio = await db.PromediosMateriaPeriodo.AsNoTracking()
            .Where(p => p.IdInscripcion == cal.IdInscripcion && p.IdMateria == cal.AsignacionDocente.IdMateria && p.IdPeriodo == cal.IdPeriodo)
            .Select(p => p.Promedio).FirstOrDefaultAsync(ct);
        return new ResultadoModificacion(aplicada, cal.Inscripcion.Estudiante.Persona.NombreCompleto,
            cal.AsignacionDocente.Materia.Nombre, anterior, nueva, promedio, idSolicitud);
    }
}
