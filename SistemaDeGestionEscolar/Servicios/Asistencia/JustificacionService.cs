using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Asistencia;

public record ParaleloItem(int IdParalelo, string Texto);

public record EstudianteBusqueda(int IdInscripcion, string Nombre, string Curso);

public record FaltaItem(int IdAsistencia, DateOnly Fecha, string Materia, string Tipo, TimeOnly? HoraLlegada, string RegistradoPor,
    bool Justificado, string? EstadoJustificacion, string? MotivoJustificacion, int? IdArchivo, int DiasHabiles, bool DentroDePlazo)
{
    /// <summary>Se puede justificar si no está justificada y no tiene una justificación Pendiente o Aprobada.</summary>
    public bool PuedeJustificar => !Justificado && (EstadoJustificacion is null or "Rechazada");
}

public record TutorItem(int IdTutor, string Nombre, string Parentesco);

public record HistorialEstudiante(int IdInscripcion, string Estudiante, string Curso, int PlazoDias, DateOnly Hoy,
    IReadOnlyList<FaltaItem> Items, IReadOnlyList<TutorItem> Tutores);

public class JustificacionEntrada
{
    public int IdInscripcion { get; set; }
    public List<int> IdsAsistencia { get; set; } = [];
    public bool UsarRango { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public string? Motivo { get; set; }
    public DateOnly? FechaPresentacion { get; set; }
    public int? IdTutorPresenta { get; set; }
}

public record ResultadoJustificacion(int Aprobadas, int Pendientes, int Total, string Estudiante);

/// <summary>UC7 - Justificar inasistencia o atraso.</summary>
public class JustificacionService(
    GestionEscolarContext db,
    ContextoAcademicoService contexto,
    IAlmacenArchivos almacen,
    AuditoriaService auditoria,
    NotificacionService notificaciones,
    IReloj reloj)
{
    public static readonly string[] ExtensionesPermitidas = ["pdf", "jpg", "jpeg", "png"];

    // ---------- Paso 2: buscar estudiante ----------

    public async Task<List<ParaleloItem>> ListarParalelosAsync(int idPersona, bool esDirector, CancellationToken ct = default)
    {
        var gestion = await contexto.GestionVigenteAsync(ct);
        var consulta = db.Inscripciones.AsNoTracking().Where(i => i.IdGestion == gestion.IdGestion && i.Estado == "Activa");
        if (!esDirector)
        {
            var propios = await contexto.RequerirAsignacionesAsync(idPersona, ct);
            var ids = propios.Select(a => a.IdParalelo).Distinct().ToList();
            consulta = consulta.Where(i => ids.Contains(i.IdParalelo));
        }
        return await consulta.Select(i => new { i.IdParalelo, i.Paralelo.Curso.Grado, i.Paralelo.Letra, Curso = i.Paralelo.Curso.Nombre })
            .Distinct().OrderBy(p => p.Grado).ThenBy(p => p.Letra)
            .Select(p => new ParaleloItem(p.IdParalelo, p.Curso + " " + p.Letra)).ToListAsync(ct);
    }

    public async Task<List<EstudianteBusqueda>> BuscarAsync(int idPersona, bool esDirector, int? idParalelo, string? texto,
        CancellationToken ct = default)
    {
        texto = texto?.Trim();
        if (idParalelo is null && string.IsNullOrEmpty(texto))
            throw new ErrorNegocio("Elija un curso o escriba el nombre o apellido del estudiante.");
        var gestion = await contexto.GestionVigenteAsync(ct);
        var consulta = db.Inscripciones.AsNoTracking().Where(i => i.IdGestion == gestion.IdGestion && i.Estado == "Activa");
        if (!esDirector)
        {
            var propios = (await contexto.RequerirAsignacionesAsync(idPersona, ct)).Select(a => a.IdParalelo).Distinct().ToList();
            if (idParalelo is not null && !propios.Contains(idParalelo.Value))
                throw new ErrorNegocio("No dicta clases en ese curso, por lo que no puede ver su historial de asistencia.");
            consulta = consulta.Where(i => propios.Contains(i.IdParalelo));
        }
        if (idParalelo is not null) consulta = consulta.Where(i => i.IdParalelo == idParalelo);
        if (!string.IsNullOrEmpty(texto))
            consulta = consulta.Where(i => (i.Estudiante.Persona.Nombres + " " + i.Estudiante.Persona.Apellidos).Contains(texto)
                                           || (i.Estudiante.Persona.Apellidos + " " + i.Estudiante.Persona.Nombres).Contains(texto));
        return await consulta.OrderBy(i => i.Estudiante.Persona.Apellidos).ThenBy(i => i.Estudiante.Persona.Nombres).Take(100)
            .Select(i => new EstudianteBusqueda(i.IdInscripcion, i.Estudiante.Persona.Apellidos + ", " + i.Estudiante.Persona.Nombres,
                i.Paralelo.Curso.Nombre + " " + i.Paralelo.Letra)).ToListAsync(ct);
    }

    // ---------- Pasos 3-5: historial ----------

    public async Task<HistorialEstudiante> ObtenerHistorialAsync(int idPersona, bool esDirector, int idInscripcion, CancellationToken ct = default)
    {
        var inscripcion = await InscripcionAutorizadaAsync(idPersona, esDirector, idInscripcion, ct);
        var plazo = await PlazoAsync(inscripcion.IdGestion, ct);
        var hoy = reloj.Hoy;

        var filas = await db.Asistencias.AsNoTracking()
            .Where(a => a.IdInscripcion == idInscripcion && (a.Estado == "Falta" || a.Estado == "Atraso")
                        && a.SesionClase.Bloque.AsignacionDocente.IdGestion == inscripcion.IdGestion)
            .OrderByDescending(a => a.SesionClase.Fecha).ThenByDescending(a => a.IdAsistencia)
            .Select(a => new
            {
                a.IdAsistencia, a.SesionClase.Fecha, Materia = a.SesionClase.Bloque.AsignacionDocente.Materia.Nombre,
                a.Estado, a.HoraLlegada, a.Justificado,
                Registrador = a.SesionClase.UsuarioRegistro.Persona != null
                    ? a.SesionClase.UsuarioRegistro.Persona.Nombres + " " + a.SesionClase.UsuarioRegistro.Persona.Apellidos
                    : a.SesionClase.UsuarioRegistro.NombreUsuario,
                Just = db.Justificaciones.Where(j => j.IdAsistencia == a.IdAsistencia)
                    .Select(j => new { j.IdJustificacion, j.Estado, j.Motivo }).FirstOrDefault()
            }).ToListAsync(ct);

        var idsJust = filas.Where(f => f.Just != null).Select(f => f.Just!.IdJustificacion).ToList();
        var archivos = await db.ArchivosAdjuntos.AsNoTracking().Where(a => a.IdJustificacion != null && idsJust.Contains(a.IdJustificacion.Value))
            .OrderBy(a => a.IdArchivo).Select(a => new { IdJ = a.IdJustificacion!.Value, a.IdArchivo }).ToListAsync(ct);

        var items = filas.Select(f =>
        {
            var dias = DiasHabiles(f.Fecha, hoy);
            var idArchivo = f.Just is null ? (int?)null : archivos.Where(a => a.IdJ == f.Just.IdJustificacion).Select(a => (int?)a.IdArchivo).LastOrDefault();
            return new FaltaItem(f.IdAsistencia, f.Fecha, f.Materia, f.Estado, f.HoraLlegada, f.Registrador, f.Justificado,
                f.Just?.Estado, f.Just?.Motivo, idArchivo, dias, dias <= plazo);
        }).ToList();

        var tutores = await db.EstudiantesTutores.AsNoTracking().Where(t => t.IdEstudiante == inscripcion.IdEstudiante)
            .OrderByDescending(t => t.EsContactoPrincipal)
            .Select(t => new TutorItem(t.IdTutor, t.Tutor.Persona.Nombres + " " + t.Tutor.Persona.Apellidos, t.Parentesco)).ToListAsync(ct);

        var curso = await db.Paralelos.AsNoTracking().Where(p => p.IdParalelo == inscripcion.IdParalelo)
            .Select(p => p.Curso.Nombre + " " + p.Letra).FirstAsync(ct);
        return new HistorialEstudiante(idInscripcion, inscripcion.Estudiante.Persona.NombreCompleto, curso, plazo, hoy, items, tutores);
    }

    // ---------- Pasos 6-9, 6.a, 7.a ----------

    public async Task<ResultadoJustificacion> JustificarAsync(int idUsuario, int idPersona, bool esDirector,
        JustificacionEntrada entrada, IFormFile? respaldo, CancellationToken ct = default)
    {
        var inscripcion = await InscripcionAutorizadaAsync(idPersona, esDirector, entrada.IdInscripcion, ct);
        var plazo = await PlazoAsync(inscripcion.IdGestion, ct);
        var hoy = reloj.Hoy;
        var ahora = reloj.Ahora;

        var motivo = (entrada.Motivo ?? string.Empty).Trim();
        if (motivo.Length == 0) throw new ErrorNegocio("El motivo de la justificación es obligatorio.");
        if (motivo.Length > 300) throw new ErrorNegocio("El motivo no puede superar los 300 caracteres.");
        var presentacion = entrada.FechaPresentacion ?? hoy;
        if (presentacion > hoy) throw new ErrorNegocio("La fecha de presentación no puede ser futura.");
        if (entrada.IdTutorPresenta is { } idTutor
            && !await db.EstudiantesTutores.AnyAsync(t => t.IdEstudiante == inscripcion.IdEstudiante && t.IdTutor == idTutor, ct))
            throw new ErrorNegocio("El tutor indicado no pertenece a este estudiante.");

        // Asistencias a justificar: seleccionadas o todas las elegibles del rango (6.a).
        var historial = await ObtenerHistorialAsync(idPersona, esDirector, entrada.IdInscripcion, ct);
        List<FaltaItem> elegidas;
        if (entrada.UsarRango)
        {
            if (entrada.Desde is null || entrada.Hasta is null) throw new ErrorNegocio("Indique la fecha inicial y final del rango.");
            if (entrada.Desde > entrada.Hasta) throw new ErrorNegocio("La fecha inicial del rango no puede ser posterior a la final.");
            elegidas = historial.Items.Where(i => i.PuedeJustificar && i.Fecha >= entrada.Desde && i.Fecha <= entrada.Hasta).ToList();
            if (elegidas.Count == 0) throw new ErrorNegocio("No hay faltas ni atrasos sin justificar en ese rango de fechas.");
        }
        else
        {
            if (entrada.IdsAsistencia.Count == 0) throw new ErrorNegocio("Seleccione al menos una falta o atraso.");
            elegidas = [];
            foreach (var id in entrada.IdsAsistencia.Distinct())
            {
                var item = historial.Items.FirstOrDefault(i => i.IdAsistencia == id)
                    ?? throw new ErrorNegocio("Uno de los registros seleccionados no pertenece al historial del estudiante.");
                if (!item.PuedeJustificar)
                    throw new ErrorNegocio($"La inasistencia del {Formato.Fecha(item.Fecha)} ({item.Materia}) ya está justificada o tiene una justificación en trámite.");
                elegidas.Add(item);
            }
        }

        ArchivoGuardado? guardado = null;
        if (respaldo is { Length: > 0 })
            guardado = await almacen.GuardarAsync(respaldo, "justificaciones", ExtensionesPermitidas, ct);

        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var ids = elegidas.Select(e => e.IdAsistencia).ToList();
            var asistencias = await db.Asistencias.Where(a => ids.Contains(a.IdAsistencia)).ToDictionaryAsync(a => a.IdAsistencia, ct);
            var existentes = await db.Justificaciones.Where(j => ids.Contains(j.IdAsistencia)).ToDictionaryAsync(j => j.IdAsistencia, ct);
            var nuevas = new List<(FaltaItem Item, Justificacion Just, bool Aprobada)>();

            foreach (var item in elegidas)
            {
                var aprobada = item.DentroDePlazo;
                existentes.TryGetValue(item.IdAsistencia, out var just);
                if (just is null)
                {
                    just = new Justificacion { IdAsistencia = item.IdAsistencia };
                    db.Justificaciones.Add(just);
                }
                just.IdTutorPresenta = entrada.IdTutorPresenta;
                just.IdUsuarioValida = aprobada ? idUsuario : null;
                just.Motivo = motivo;
                just.FechaPresentacion = presentacion;
                just.FechaRegistro = ahora;
                just.Estado = aprobada ? "Aprobada" : "Pendiente";
                nuevas.Add((item, just, aprobada));
            }
            await db.SaveChangesAsync(ct); // ids de las justificaciones

            foreach (var (item, just, aprobada) in nuevas)
            {
                if (guardado is not null)
                    db.ArchivosAdjuntos.Add(new ArchivoAdjunto
                    {
                        IdJustificacion = just.IdJustificacion, Nombre = guardado.Nombre, Formato = guardado.Formato,
                        TamanoBytes = guardado.TamanoBytes, Ruta = guardado.RutaRelativa, FechaSubida = ahora
                    });
                auditoria.Registrar(idUsuario, "Crear", "Justificacion", just.IdJustificacion, "estado", null, just.Estado, motivo);
                if (aprobada)
                {
                    asistencias[item.IdAsistencia].Justificado = true;
                    auditoria.Registrar(idUsuario, "Modificar", "AsistenciaEstudiante", item.IdAsistencia, "justificado", "0", "1", motivo);
                }
                else
                {
                    var solicitud = new SolicitudAutorizacion
                    {
                        IdUsuarioSolicitante = idUsuario, IdJustificacion = just.IdJustificacion, Tipo = "JustificacionFueraPlazo",
                        Motivo = motivo, Estado = "Pendiente", FechaSolicitud = ahora
                    };
                    db.Solicitudes.Add(solicitud);
                    await db.SaveChangesAsync(ct);
                    await notificaciones.NotificarDirectoresAsync("SolicitudJustificacion", "Justificación fuera de plazo",
                        $"{await contexto.NombreDeUsuarioAsync(idUsuario, ct)} solicita justificar la inasistencia de {historial.Estudiante} del " +
                        $"{Formato.Fecha(item.Fecha)} ({item.Materia}): {item.DiasHabiles} días hábiles de antigüedad, plazo de {plazo}. Motivo: {motivo}",
                        "SolicitudAutorizacion", solicitud.IdSolicitud, ct);
                }
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            var aprobadas = nuevas.Count(n => n.Aprobada);
            return new ResultadoJustificacion(aprobadas, nuevas.Count - aprobadas, nuevas.Count, historial.Estudiante);
        }
        catch
        {
            if (guardado is not null) almacen.EliminarSiExiste(guardado.RutaRelativa);
            throw;
        }
    }

    // ---------- Descarga del respaldo ----------

    public async Task<AdjuntoDescarga?> ObtenerRespaldoAsync(int idPersona, bool esDirector, int idArchivo, CancellationToken ct = default)
    {
        var archivo = await db.ArchivosAdjuntos.AsNoTracking().FirstOrDefaultAsync(a => a.IdArchivo == idArchivo && a.IdJustificacion != null, ct);
        if (archivo is null) return null;
        var idInscripcion = await db.Justificaciones.Where(j => j.IdJustificacion == archivo.IdJustificacion)
            .Select(j => j.Asistencia.IdInscripcion).FirstAsync(ct);
        await InscripcionAutorizadaAsync(idPersona, esDirector, idInscripcion, ct);
        var flujo = almacen.Abrir(archivo.Ruta);
        return flujo is null ? null : new AdjuntoDescarga(flujo, archivo.Nombre, Formato.TipoContenido(archivo.Formato));
    }

    // ---------- Auxiliares ----------

    /// <summary>Días hábiles (lunes a viernes) transcurridos después de la fecha de la sesión y hasta hoy, inclusive.</summary>
    public static int DiasHabiles(DateOnly desde, DateOnly hasta)
    {
        var dias = 0;
        for (var d = desde.AddDays(1); d <= hasta; d = d.AddDays(1))
            if (d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) dias++;
        return dias;
    }

    /// <summary>Requisito 4: solo los profesores que dictan clases al estudiante y el Director acceden a su historial.</summary>
    private async Task<Inscripcion> InscripcionAutorizadaAsync(int idPersona, bool esDirector, int idInscripcion, CancellationToken ct)
    {
        var gestion = await contexto.GestionVigenteAsync(ct);
        var inscripcion = await db.Inscripciones.AsNoTracking().Include(i => i.Estudiante).ThenInclude(e => e.Persona)
            .FirstOrDefaultAsync(i => i.IdInscripcion == idInscripcion && i.IdGestion == gestion.IdGestion && i.Estado == "Activa", ct)
            ?? throw new ErrorNegocio("El estudiante no tiene una inscripción activa en la gestión vigente.");
        if (!esDirector)
        {
            var dicta = await db.AsignacionesDocentes.AnyAsync(a => a.IdDocente == idPersona && a.Estado == "Vigente"
                && a.IdGestion == inscripcion.IdGestion && a.IdParalelo == inscripcion.IdParalelo, ct);
            if (!dicta) throw new ErrorNegocio("Solo los profesores que dictan clases al estudiante y el Director pueden ver su historial de asistencia.");
        }
        return inscripcion;
    }

    private async Task<int> PlazoAsync(int idGestion, CancellationToken ct) =>
        await db.ParametrosAsistencia.AsNoTracking().Where(p => p.IdGestion == idGestion)
            .Select(p => (int?)p.DiasPlazoJustificacion).FirstOrDefaultAsync(ct)
        ?? throw new ErrorNegocio("No hay parámetros de asistencia configurados para la gestión vigente.");
}
