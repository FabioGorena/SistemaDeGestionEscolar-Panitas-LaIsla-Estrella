using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Asistencia;
using SistemaDeGestionEscolar.Servicios.Calificaciones;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Autorizaciones;

public record SolicitudVista(int IdSolicitud, string Tipo, string TipoTexto, string Solicitante, DateTime FechaSolicitud,
    string Motivo, string Estado, DateTime? FechaRespuesta, string? Aprobador, string Detalle, int? IdArchivo);

/// <summary>
/// Solicitudes de autorización (UC2 periodo cerrado, UC6 registro tardío, UC7 justificación fuera de plazo)
/// y su resolución por parte del Director. Al aprobar, el efecto se aplica en una transacción.
/// </summary>
public class SolicitudAutorizacionService(
    GestionEscolarContext db,
    ContextoAcademicoService contexto,
    ModificacionCalificacionService modificacion,
    AuditoriaService auditoria,
    NotificacionService notificaciones,
    IReloj reloj)
{
    public static string TextoTipo(string tipo) => tipo switch
    {
        "ModificarNota" => "Modificación de nota (periodo cerrado)",
        "AsistenciaTardia" => "Registro de asistencia de un día anterior",
        "JustificacionFueraPlazo" => "Justificación fuera de plazo",
        _ => tipo
    };

    public Task<int> ContarPendientesAsync(CancellationToken ct = default) =>
        db.Solicitudes.CountAsync(s => s.Estado == "Pendiente", ct);

    public Task<Dictionary<string, int>> ContarPorEstadoAsync(CancellationToken ct = default) =>
        db.Solicitudes.AsNoTracking().GroupBy(s => s.Estado)
            .Select(g => new { Estado = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(g => g.Estado, g => g.Cantidad, ct);

    /// <summary>Lista las solicitudes (todas para el Director, o solo las propias si se indica el solicitante).</summary>
    public async Task<List<SolicitudVista>> ListarAsync(int? idUsuarioSolicitante, string? estado, int maximo = 100, CancellationToken ct = default)
    {
        var consulta = db.Solicitudes.AsNoTracking().AsQueryable();
        if (idUsuarioSolicitante is not null) consulta = consulta.Where(s => s.IdUsuarioSolicitante == idUsuarioSolicitante);
        if (estado is not null) consulta = consulta.Where(s => s.Estado == estado);
        var filas = await consulta.OrderBy(s => s.Estado == "Pendiente" ? 0 : 1).ThenByDescending(s => s.FechaSolicitud)
            .ThenByDescending(s => s.IdSolicitud).Take(maximo)
            .Select(s => new
            {
                s.IdSolicitud, s.Tipo, s.FechaSolicitud, s.Motivo, s.Estado, s.FechaRespuesta, s.ValorPropuesto,
                s.IdCalificacion, s.IdSesionClase, s.IdJustificacion,
                Solicitante = s.UsuarioSolicitante.Persona != null
                    ? s.UsuarioSolicitante.Persona.Nombres + " " + s.UsuarioSolicitante.Persona.Apellidos : s.UsuarioSolicitante.NombreUsuario,
                Aprobador = s.UsuarioAprobador == null ? null
                    : s.UsuarioAprobador.Persona != null ? s.UsuarioAprobador.Persona.Nombres + " " + s.UsuarioAprobador.Persona.Apellidos
                    : s.UsuarioAprobador.NombreUsuario
            }).ToListAsync(ct);

        var lista = new List<SolicitudVista>();
        foreach (var s in filas)
        {
            var (detalle, idArchivo) = await DetalleAsync(s.Tipo, s.ValorPropuesto, s.IdCalificacion, s.IdSesionClase, s.IdJustificacion, ct);
            lista.Add(new SolicitudVista(s.IdSolicitud, s.Tipo, TextoTipo(s.Tipo, s.ValorPropuesto), s.Solicitante, s.FechaSolicitud, s.Motivo, s.Estado,
                s.FechaRespuesta, s.Aprobador, detalle, idArchivo));
        }
        return lista;
    }

    private async Task<(string Detalle, int? IdArchivo)> DetalleAsync(string tipo, string? valor, int? idCalificacion, int? idSesion,
        int? idJustificacion, CancellationToken ct)
    {
        switch (tipo)
        {
            case "ModificarNota" when idCalificacion is not null:
            {
                var c = await db.Calificaciones.AsNoTracking().Where(x => x.IdCalificacion == idCalificacion)
                    .Select(x => new
                    {
                        Estudiante = x.Inscripcion.Estudiante.Persona.Apellidos + ", " + x.Inscripcion.Estudiante.Persona.Nombres,
                        Materia = x.AsignacionDocente.Materia.Nombre, Periodo = x.Periodo.Nombre, x.Nota, x.Descripcion
                    }).FirstOrDefaultAsync(ct);
                if (c is not null && EsAlta(valor))
                    return ($"{c.Estudiante} - {c.Materia}, {c.Periodo} ({c.Descripcion}): publicar nota {Formato.Nota(c.Nota)}", null);
                return c is null ? ("Calificación no encontrada", null)
                    : ($"{c.Estudiante} - {c.Materia}, {c.Periodo} ({c.Descripcion}): nota actual {Formato.Nota(c.Nota)}, nota propuesta {valor}", null);
            }
            case "AsistenciaTardia":
            {
                var (idBloque, fecha) = RegistroAsistenciaService.Interpretar(valor);
                if (idBloque is not null && fecha is not null)
                {
                    var clase = await db.BloquesHorarios.AsNoTracking().Where(b => b.IdBloque == idBloque)
                        .Select(b => b.AsignacionDocente.Paralelo.Curso.Nombre + " " + b.AsignacionDocente.Paralelo.Letra + " - " + b.AsignacionDocente.Materia.Nombre)
                        .FirstOrDefaultAsync(ct) ?? $"Bloque {idBloque}";
                    return ($"{clase}, clase del {Formato.Fecha(fecha.Value)}", null);
                }
                if (idSesion is not null)
                {
                    var s = await db.SesionesClase.AsNoTracking().Where(x => x.IdSesionClase == idSesion)
                        .Select(x => new { x.Fecha, Clase = x.Bloque.AsignacionDocente.Paralelo.Curso.Nombre + " " + x.Bloque.AsignacionDocente.Paralelo.Letra
                            + " - " + x.Bloque.AsignacionDocente.Materia.Nombre }).FirstOrDefaultAsync(ct);
                    if (s is not null) return ($"{s.Clase}, clase del {Formato.Fecha(s.Fecha)}", null);
                }
                return ("Registro de asistencia tardío", null);
            }
            case "JustificacionFueraPlazo" when idJustificacion is not null:
            {
                var j = await db.Justificaciones.AsNoTracking().Where(x => x.IdJustificacion == idJustificacion)
                    .Select(x => new
                    {
                        Estudiante = x.Asistencia.Inscripcion.Estudiante.Persona.Apellidos + ", " + x.Asistencia.Inscripcion.Estudiante.Persona.Nombres,
                        x.Asistencia.Estado, x.Asistencia.SesionClase.Fecha,
                        Materia = x.Asistencia.SesionClase.Bloque.AsignacionDocente.Materia.Nombre
                    }).FirstOrDefaultAsync(ct);
                var idArchivo = await db.ArchivosAdjuntos.AsNoTracking().Where(a => a.IdJustificacion == idJustificacion)
                    .OrderByDescending(a => a.IdArchivo).Select(a => (int?)a.IdArchivo).FirstOrDefaultAsync(ct);
                if (j is null) return ("Justificación no encontrada", null);
                var dias = JustificacionService.DiasHabiles(j.Fecha, reloj.Hoy);
                return ($"{j.Estudiante} - {j.Estado} del {Formato.Fecha(j.Fecha)} ({j.Materia}), {dias} días hábiles de antigüedad", idArchivo);
            }
            default:
                return ("Sin detalle", null);
        }
    }

    // ---------- Resolver (Director) ----------

    public async Task ResolverAsync(int idDirector, int idSolicitud, bool aprobar, string? comentario, CancellationToken ct = default)
    {
        var comentarioLimpio = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        if (!aprobar && comentarioLimpio is null) throw new ErrorNegocio("Indique el motivo del rechazo.");
        if (comentarioLimpio is { Length: > 250 }) throw new ErrorNegocio("El comentario no puede superar los 250 caracteres.");

        var solicitud = await db.Solicitudes.FirstOrDefaultAsync(s => s.IdSolicitud == idSolicitud, ct)
            ?? throw new ErrorNegocio("La solicitud no existe.");
        if (solicitud.Estado != "Pendiente") throw new ErrorNegocio("La solicitud ya fue respondida.");

        var director = await contexto.NombreDeUsuarioAsync(idDirector, ct);
        var nuevoEstado = aprobar ? "Aprobada" : "Rechazada";
        var ahora = reloj.Ahora;
        var resumen = await DetalleAsync(solicitud.Tipo, solicitud.ValorPropuesto, solicitud.IdCalificacion, solicitud.IdSesionClase,
            solicitud.IdJustificacion, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        solicitud.Estado = nuevoEstado;
        solicitud.IdUsuarioAprobador = idDirector;
        solicitud.FechaRespuesta = ahora;

        switch (solicitud.Tipo)
        {
            case "ModificarNota": await ResolverNotaAsync(solicitud, aprobar, director, ct); break;
            case "JustificacionFueraPlazo": await ResolverJustificacionAsync(solicitud, aprobar, idDirector, director, ct); break;
            case "AsistenciaTardia": break; // la aprobación solo habilita al profesor a registrar esa fecha
        }

        auditoria.Registrar(idDirector, "CambiarEstado", "SolicitudAutorizacion", solicitud.IdSolicitud, "estado",
            "Pendiente", nuevoEstado, comentarioLimpio);

        var mensaje = $"Su solicitud ({TextoTipo(solicitud.Tipo, solicitud.ValorPropuesto)}: {resumen.Detalle}) fue {(aprobar ? "aprobada" : "rechazada")} por {director}.";
        if (solicitud.Tipo == "AsistenciaTardia" && aprobar) mensaje += " Ya puede registrar la asistencia de esa fecha.";
        if (solicitud.Tipo == "ModificarNota" && !aprobar)
            mensaje += EsAlta(solicitud.ValorPropuesto) ? " La nota no se publicó." : " La nota no se modificó.";
        if (solicitud.Tipo == "JustificacionFueraPlazo" && !aprobar) mensaje += " La inasistencia se mantiene sin justificar.";
        if (comentarioLimpio is not null) mensaje += $" Comentario: {comentarioLimpio}";
        await notificaciones.NotificarUsuarioAsync(solicitud.IdUsuarioSolicitante, "RespuestaSolicitud",
            $"Solicitud {nuevoEstado.ToLowerInvariant()}", mensaje, "SolicitudAutorizacion", solicitud.IdSolicitud, ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task ResolverNotaAsync(SolicitudAutorizacion solicitud, bool aprobar, string director, CancellationToken ct)
    {
        if (!aprobar) return; // la nota no cambia
        var cal = await db.Calificaciones.FirstOrDefaultAsync(c => c.IdCalificacion == solicitud.IdCalificacion, ct)
            ?? throw new ErrorNegocio("La calificación de la solicitud ya no existe.");
        var valor = solicitud.ValorPropuesto;
        if (valor is not null && EsAlta(valor))
        {
            var propuesta = NotaEntera.Validar(valor[RegistroCalificacionesService.PrefijoAlta.Length..]);
            if (cal.Estado != "Borrador" || cal.Nota != propuesta)
                throw new ErrorNegocio("La calificación ya no coincide con la propuesta de registro.");
            cal.Estado = "Publicada";
            auditoria.Registrar(solicitud.IdUsuarioSolicitante, "CambiarEstado", "Calificacion", cal.IdCalificacion,
                "estado", "Borrador", "Publicada", $"Registro autorizado por {director}.");
            return;
        }
        var nota = NotaEntera.Validar(valor);
        if (cal.Nota == nota) return;
        // El cambio queda a nombre del profesor solicitante, con la constancia de quién lo autorizó.
        modificacion.AplicarNota(cal, nota, solicitud.IdUsuarioSolicitante, $"{solicitud.Motivo} (autorizado por {director})");
    }

    private static bool EsAlta(string? valor) =>
        valor?.StartsWith(RegistroCalificacionesService.PrefijoAlta, StringComparison.Ordinal) == true;

    private static string TextoTipo(string tipo, string? valor) => tipo == "ModificarNota" && EsAlta(valor)
        ? "Registro de calificación (periodo cerrado)"
        : TextoTipo(tipo);

    private async Task ResolverJustificacionAsync(SolicitudAutorizacion solicitud, bool aprobar, int idDirector, string director, CancellationToken ct)
    {
        var just = await db.Justificaciones.Include(j => j.Asistencia).FirstOrDefaultAsync(j => j.IdJustificacion == solicitud.IdJustificacion, ct)
            ?? throw new ErrorNegocio("La justificación de la solicitud ya no existe.");
        if (just.Estado != "Pendiente") throw new ErrorNegocio("La justificación ya no está pendiente.");

        just.IdUsuarioValida = idDirector;
        if (aprobar)
        {
            just.Estado = "Aprobada";
            just.Asistencia.Justificado = true;
            auditoria.Registrar(idDirector, "Modificar", "AsistenciaEstudiante", just.IdAsistencia, "justificado", "0", "1",
                $"{just.Motivo} (autorizado por {director})");
        }
        else
        {
            just.Estado = "Rechazada";
        }
        auditoria.Registrar(idDirector, "CambiarEstado", "Justificacion", just.IdJustificacion, "estado", "Pendiente", just.Estado, just.Motivo);
    }
}
