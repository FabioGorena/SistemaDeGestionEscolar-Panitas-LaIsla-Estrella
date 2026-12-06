using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Asistencia;

public record ClaseVista(int IdBloque, int IdAsignacion, string Curso, string Materia, string? Aula,
    byte DiaSemana, TimeOnly HoraInicio, TimeOnly HoraFin)
{
    public string Etiqueta => $"{Curso} - {Materia}";
    public string Horario => $"{Formato.Dias[DiaSemana]} {Formato.Hora(HoraInicio)}-{Formato.Hora(HoraFin)}";
}

public record ClasesDelProfesor(IReadOnlyList<ClaseVista> EnCurso, IReadOnlyList<ClaseVista> DeHoy, IReadOnlyList<ClaseVista> Todas);

public record AlumnoAsistencia(int IdInscripcion, string Nombre, string Estado, TimeOnly? HoraLlegada, bool Justificado);

public record SesionExistente(int IdSesion, string RegistradaPor, DateTime HoraRegistro, string Estado);

public record HojaAsistencia(ClaseVista Clase, DateOnly Fecha, bool EsDiaAnterior, SesionExistente? Existente, bool PuedeEditar,
    TimeOnly HoraPorDefecto, int ToleranciaMinutos, IReadOnlyList<AlumnoAsistencia> Alumnos);

public class MarcaAlumno
{
    public int IdInscripcion { get; set; }
    public string? Estado { get; set; }
    public TimeOnly? HoraLlegada { get; set; }
}

public record ContadorAlumno(int IdInscripcion, string Nombre, string Estado, int Faltas, int Atrasos, bool SuperaLimite);

public record ResultadoAsistencia(ClaseVista Clase, DateOnly Fecha, bool EraCorreccion, int Presentes, int Faltas, int Atrasos,
    IReadOnlyList<string> Correcciones, IReadOnlyList<ContadorAlumno> Contadores, int MaxFaltasMes, int MaxAtrasosMes,
    IReadOnlyList<string> Avisos);

public record SolicitudTardia(int IdSolicitud, int IdBloque, DateOnly Fecha, string Clase, string Motivo, string Estado,
    bool Usada, DateTime FechaSolicitud)
{
    public bool PuedeRegistrar => Estado == "Aprobada" && !Usada;
}

/// <summary>UC6 - Registrar asistencia de estudiantes.</summary>
public partial class RegistroAsistenciaService(
    GestionEscolarContext db,
    ContextoAcademicoService contexto,
    AuditoriaService auditoria,
    NotificacionService notificaciones,
    INotificadorFaltasRecurrentes notificadorFaltas,
    IReloj reloj,
    ILogger<RegistroAsistenciaService> log)
{
    private static readonly string[] Estados = ["Presente", "Falta", "Atraso"];

    [GeneratedRegex(@"^idBloque=(\d+);fecha=(\d{4}-\d{2}-\d{2})$")]
    private static partial Regex PatronSolicitud();

    public static string ValorSolicitud(int idBloque, DateOnly fecha) => $"idBloque={idBloque};fecha={Formato.FechaIso(fecha)}";

    // ---------- Pasos 1-2: clase en curso / clases del día ----------

    public async Task<ClasesDelProfesor> ListarClasesAsync(int idPersona, CancellationToken ct = default)
    {
        var gestion = await contexto.GestionVigenteAsync(ct);
        var filas = await db.BloquesHorarios.AsNoTracking()
            .Where(b => b.AsignacionDocente.IdDocente == idPersona && b.AsignacionDocente.Estado == "Vigente"
                        && b.AsignacionDocente.IdGestion == gestion.IdGestion)
            .OrderBy(b => b.DiaSemana).ThenBy(b => b.HoraInicio)
            .Select(b => new ClaseVista(b.IdBloque, b.IdAsignacionDocente,
                b.AsignacionDocente.Paralelo.Curso.Nombre + " " + b.AsignacionDocente.Paralelo.Letra,
                b.AsignacionDocente.Materia.Nombre, b.Espacio != null ? b.Espacio.Nombre : null,
                b.DiaSemana, b.HoraInicio, b.HoraFin)).ToListAsync(ct);
        if (filas.Count == 0) throw new ErrorNegocio(ContextoAcademicoService.MensajeSinAsignaciones);

        var diaHoy = Formato.DiaSemana(reloj.Hoy);
        var hora = TimeOnly.FromDateTime(reloj.Ahora);
        var deHoy = filas.Where(c => c.DiaSemana == diaHoy).ToList();
        var enCurso = deHoy.Where(c => hora >= c.HoraInicio && hora <= c.HoraFin).ToList();
        return new ClasesDelProfesor(enCurso, deHoy, filas);
    }

    // ---------- Pantalla de asistencia ----------

    public async Task<HojaAsistencia> PrepararAsync(int idUsuario, int idPersona, int idBloque, DateOnly fecha, CancellationToken ct = default)
    {
        var clase = await ClaseDelProfesorAsync(idPersona, idBloque, ct);
        var hoy = reloj.Hoy;
        if (fecha > hoy) throw new ErrorNegocio("No se puede registrar la asistencia de una fecha futura.");

        var sesion = await db.SesionesClase.AsNoTracking().Include(s => s.UsuarioRegistro).ThenInclude(u => u.Persona)
            .FirstOrDefaultAsync(s => s.IdBloque == idBloque && s.Fecha == fecha, ct);

        var esDiaAnterior = fecha < hoy;
        if (sesion is null)
        {
            if (fecha.DayOfWeek != DayOfWeekDe(clase.DiaSemana))
                throw new ErrorNegocio($"La clase es de los {Formato.Dias[clase.DiaSemana].ToLowerInvariant()}; la fecha elegida no coincide.");
            if (esDiaAnterior)
                _ = await SolicitudAprobadaAsync(idUsuario, idBloque, fecha, ct)
                    ?? throw new ErrorNegocio("El registro de un día anterior requiere la autorización del Director. Envíe una solicitud de registro tardío.");
        }

        var asignacion = await db.AsignacionesDocentes.AsNoTracking().FirstAsync(a => a.IdAsignacionDocente == clase.IdAsignacion, ct);
        var inscritos = await contexto.InscritosActivosAsync(asignacion.IdParalelo, asignacion.IdGestion, ct);
        var existentes = sesion is null
            ? new Dictionary<int, AsistenciaEstudiante>()
            : await db.Asistencias.AsNoTracking().Where(a => a.IdSesionClase == sesion.IdSesionClase)
                .ToDictionaryAsync(a => a.IdInscripcion, ct);

        var alumnos = inscritos.Select(i => existentes.TryGetValue(i.IdInscripcion, out var a)
            ? new AlumnoAsistencia(i.IdInscripcion, i.Estudiante.Persona.ApellidosNombres, a.Estado, a.HoraLlegada, a.Justificado)
            : new AlumnoAsistencia(i.IdInscripcion, i.Estudiante.Persona.ApellidosNombres, "Presente", null, false)).ToList();

        var tolerancia = await db.ParametrosAsistencia.AsNoTracking().Where(p => p.IdGestion == asignacion.IdGestion)
            .Select(p => p.ToleranciaMinutos).FirstOrDefaultAsync(ct);

        SesionExistente? existente = sesion is null ? null : new SesionExistente(sesion.IdSesionClase,
            sesion.UsuarioRegistro.Persona != null ? sesion.UsuarioRegistro.Persona.NombreCompleto : sesion.UsuarioRegistro.NombreUsuario,
            sesion.HoraRegistro, sesion.Estado);
        var puedeEditar = sesion is null || fecha == hoy; // 3.a: corregir solo el mismo día
        var horaDefecto = fecha == hoy ? TimeOnly.FromDateTime(reloj.Ahora) : clase.HoraInicio;
        return new HojaAsistencia(clase, fecha, esDiaAnterior, existente, puedeEditar, horaDefecto, tolerancia, alumnos);
    }

    // ---------- Guardar (pasos 5-9, 3.a, 4.a, 8.a) ----------

    public async Task<ResultadoAsistencia> GuardarAsync(int idUsuario, int idPersona, int idBloque, DateOnly fecha,
        IReadOnlyList<MarcaAlumno> marcas, CancellationToken ct = default)
    {
        var hoja = await PrepararAsync(idUsuario, idPersona, idBloque, fecha, ct);
        if (!hoja.PuedeEditar)
            throw new ErrorNegocio("La asistencia de esta clase solo se puede corregir el mismo día en que se registró.");

        var asignacion = await db.AsignacionesDocentes.AsNoTracking().FirstAsync(a => a.IdAsignacionDocente == hoja.Clase.IdAsignacion, ct);
        var porInscripcion = new Dictionary<int, MarcaAlumno>();
        foreach (var m in marcas)
        {
            if (hoja.Alumnos.All(a => a.IdInscripcion != m.IdInscripcion))
                throw new ErrorNegocio("La lista contiene un estudiante que no está inscrito en este curso.");
            if (m.Estado is null || !Estados.Contains(m.Estado))
                throw new ErrorNegocio("Estado de asistencia no válido.");
            porInscripcion[m.IdInscripcion] = m;
        }

        // Estado final por alumno: lo enviado, o lo que ya tenía (Presente si es nuevo).
        var finales = new List<(AlumnoAsistencia Alumno, string Estado, TimeOnly? Hora)>();
        foreach (var alumno in hoja.Alumnos)
        {
            var estado = porInscripcion.TryGetValue(alumno.IdInscripcion, out var m) ? m.Estado! : alumno.Estado;
            TimeOnly? hora = estado == "Atraso"
                ? (m?.HoraLlegada ?? (alumno.Estado == "Atraso" ? alumno.HoraLlegada : null))
                : null;
            if (estado == "Atraso" && hora is null)
                throw new ErrorNegocio($"Indique la hora de llegada de {alumno.Nombre}.");
            finales.Add((alumno, estado, hora));
        }

        var correcciones = new List<string>();
        var ahora = reloj.Ahora;
        var anterior = hoja.Existente is not null;

        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            if (!anterior)
            {
                var solicitud = fecha < reloj.Hoy ? await SolicitudAprobadaAsync(idUsuario, idBloque, fecha, ct) : null;
                var sesion = new SesionClase
                {
                    IdBloque = idBloque, IdUsuarioRegistro = idUsuario, Fecha = fecha,
                    HoraRegistro = ahora, Estado = "Registrada"
                };
                db.SesionesClase.Add(sesion);
                await db.SaveChangesAsync(ct);
                foreach (var f in finales)
                    db.Asistencias.Add(new AsistenciaEstudiante
                    {
                        IdSesionClase = sesion.IdSesionClase, IdInscripcion = f.Alumno.IdInscripcion,
                        Estado = f.Estado, HoraLlegada = f.Hora, Justificado = false
                    });
                if (solicitud is not null) solicitud.IdSesionClase = sesion.IdSesionClase;
                auditoria.Registrar(idUsuario, "Crear", "SesionClase", sesion.IdSesionClase, "estado", null, "Registrada",
                    fecha < reloj.Hoy ? "Registro tardío autorizado por el Director" : null);
                await db.SaveChangesAsync(ct);
            }
            else
            {
                var idSesion = hoja.Existente!.IdSesion;
                var filas = await db.Asistencias.Where(a => a.IdSesionClase == idSesion).ToDictionaryAsync(a => a.IdInscripcion, ct);
                foreach (var f in finales)
                {
                    if (!filas.TryGetValue(f.Alumno.IdInscripcion, out var fila))
                    {
                        db.Asistencias.Add(new AsistenciaEstudiante
                        {
                            IdSesionClase = idSesion, IdInscripcion = f.Alumno.IdInscripcion,
                            Estado = f.Estado, HoraLlegada = f.Hora, Justificado = false
                        });
                        continue;
                    }
                    var motivo = $"Corrección de asistencia a las {Formato.Hora(TimeOnly.FromDateTime(ahora))}";
                    if (fila.Estado != f.Estado)
                    {
                        auditoria.Registrar(idUsuario, "Modificar", "AsistenciaEstudiante", fila.IdAsistencia, "estado",
                            fila.Estado, f.Estado, motivo);
                        correcciones.Add($"{f.Alumno.Nombre}: {fila.Estado} → {f.Estado}");
                        fila.Estado = f.Estado;
                        fila.HoraLlegada = f.Hora;
                    }
                    else if (f.Estado == "Atraso" && fila.HoraLlegada != f.Hora)
                    {
                        auditoria.Registrar(idUsuario, "Modificar", "AsistenciaEstudiante", fila.IdAsistencia, "horaLlegada",
                            fila.HoraLlegada is { } h ? Formato.Hora(h) : null, f.Hora is { } n ? Formato.Hora(n) : null, motivo);
                        correcciones.Add($"{f.Alumno.Nombre}: hora de llegada {Formato.Hora(f.Hora!.Value)}");
                        fila.HoraLlegada = f.Hora;
                    }
                }
                if (correcciones.Count == 0 && !db.ChangeTracker.HasChanges())
                    throw new ErrorNegocio("No hay cambios que guardar: la asistencia es igual a la ya registrada.");
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException) when (!anterior)
        {
            throw new ErrorNegocio("La asistencia de esta clase acaba de ser registrada. Vuelva a abrir la pantalla para corregirla.");
        }

        return await ConstruirResultadoAsync(hoja, asignacion, finales.Select(f => (f.Alumno, f.Estado)).ToList(), anterior, correcciones, ct);
    }

    // ---------- Pasos 7-8: contadores del mes y límite ----------

    private async Task<ResultadoAsistencia> ConstruirResultadoAsync(HojaAsistencia hoja, AsignacionDocente asignacion,
        List<(AlumnoAsistencia Alumno, string Estado)> finales, bool eraCorreccion, List<string> correcciones, CancellationToken ct)
    {
        var parametro = await db.ParametrosAsistencia.AsNoTracking().FirstOrDefaultAsync(p => p.IdGestion == asignacion.IdGestion, ct);
        var maxFaltas = parametro?.MaxFaltasMes ?? int.MaxValue;
        var maxAtrasos = parametro?.MaxAtrasosMes ?? int.MaxValue;

        var marcados = finales.Where(f => f.Estado != "Presente").ToList();
        var ids = marcados.Select(f => f.Alumno.IdInscripcion).ToList();
        var mensual = await db.AsistenciasMensuales.AsNoTracking()
            .Where(m => ids.Contains(m.IdInscripcion) && m.Anio == hoja.Fecha.Year && m.Mes == hoja.Fecha.Month)
            .ToDictionaryAsync(m => m.IdInscripcion, ct);

        var contadores = new List<ContadorAlumno>();
        var avisos = new List<string>();
        foreach (var f in marcados)
        {
            mensual.TryGetValue(f.Alumno.IdInscripcion, out var m);
            var faltas = m?.FaltasSinJustificar ?? 0;
            var atrasos = m?.AtrasosSinJustificar ?? 0;
            var supera = faltas > maxFaltas || atrasos > maxAtrasos;
            contadores.Add(new ContadorAlumno(f.Alumno.IdInscripcion, f.Alumno.Nombre, f.Estado, faltas, atrasos, supera));
            if (!supera) continue;
            try
            {
                await notificadorFaltas.NotificarAsync(f.Alumno.IdInscripcion, hoja.Fecha.Year, hoja.Fecha.Month, faltas, atrasos, ct);
            }
            catch (Exception ex)
            {
                // La asistencia ya quedó guardada; el aviso se puede reintentar al registrar otra clase.
                log.LogError(ex, "No se pudo notificar faltas recurrentes de la inscripción {Id}", f.Alumno.IdInscripcion);
                avisos.Add($"No se pudo enviar el aviso de faltas recurrentes de {f.Alumno.Nombre}.");
            }
        }

        return new ResultadoAsistencia(hoja.Clase, hoja.Fecha, eraCorreccion,
            finales.Count(f => f.Estado == "Presente"), finales.Count(f => f.Estado == "Falta"), finales.Count(f => f.Estado == "Atraso"),
            correcciones, contadores, parametro?.MaxFaltasMes ?? 0, parametro?.MaxAtrasosMes ?? 0, avisos);
    }

    // ---------- 2.b: registro de un día anterior con autorización ----------

    public async Task<int> SolicitarRegistroTardioAsync(int idUsuario, int idPersona, int idBloque, DateOnly fecha, string? motivo,
        CancellationToken ct = default)
    {
        var clase = await ClaseDelProfesorAsync(idPersona, idBloque, ct);
        var gestion = await contexto.GestionVigenteAsync(ct);
        var hoy = reloj.Hoy;
        var texto = (motivo ?? string.Empty).Trim();
        if (texto.Length == 0) throw new ErrorNegocio("El motivo del registro tardío es obligatorio.");
        if (texto.Length < 10) throw new ErrorNegocio("El motivo debe tener al menos 10 caracteres.");
        if (texto.Length > 300) throw new ErrorNegocio("El motivo no puede superar los 300 caracteres.");
        if (fecha >= hoy) throw new ErrorNegocio("La fecha debe ser anterior a hoy. Para hoy, registre la asistencia normalmente.");
        if (fecha < gestion.FechaInicioClases || fecha > gestion.FechaFin)
            throw new ErrorNegocio("La fecha debe estar dentro de la gestión académica vigente.");
        if (fecha.DayOfWeek != DayOfWeekDe(clase.DiaSemana))
            throw new ErrorNegocio($"Esa clase es de los {Formato.Dias[clase.DiaSemana].ToLowerInvariant()}; la fecha elegida no coincide.");
        if (await db.SesionesClase.AnyAsync(s => s.IdBloque == idBloque && s.Fecha == fecha, ct))
            throw new ErrorNegocio("La asistencia de esa clase ya fue registrada; solo se puede corregir el mismo día.");

        var valor = ValorSolicitud(idBloque, fecha);
        var existente = await db.Solicitudes.AnyAsync(s => s.Tipo == "AsistenciaTardia" && s.ValorPropuesto == valor
            && (s.Estado == "Pendiente" || (s.Estado == "Aprobada" && s.IdSesionClase == null)), ct);
        if (existente) throw new ErrorNegocio("Ya existe una solicitud pendiente o aprobada para esa clase y fecha.");

        var profesor = await contexto.NombreDeUsuarioAsync(idUsuario, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var solicitud = new SolicitudAutorizacion
        {
            IdUsuarioSolicitante = idUsuario, Tipo = "AsistenciaTardia", Motivo = texto, ValorPropuesto = valor,
            Estado = "Pendiente", FechaSolicitud = reloj.Ahora
        };
        db.Solicitudes.Add(solicitud);
        await db.SaveChangesAsync(ct);
        await notificaciones.NotificarDirectoresAsync("SolicitudAsistenciaTardia", "Solicitud de registro de asistencia tardío",
            $"{profesor} solicita registrar la asistencia de {clase.Etiqueta} del {Formato.Fecha(fecha)}. Motivo: {texto}",
            "SolicitudAutorizacion", solicitud.IdSolicitud, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return solicitud.IdSolicitud;
    }

    public async Task<List<SolicitudTardia>> ListarSolicitudesTardiasAsync(int idUsuario, CancellationToken ct = default)
    {
        var filas = await db.Solicitudes.AsNoTracking()
            .Where(s => s.IdUsuarioSolicitante == idUsuario && s.Tipo == "AsistenciaTardia" && s.ValorPropuesto != null)
            .OrderByDescending(s => s.FechaSolicitud).ThenByDescending(s => s.IdSolicitud).Take(30).ToListAsync(ct);
        var resultado = new List<SolicitudTardia>();
        foreach (var s in filas)
        {
            var (idBloque, fecha) = Interpretar(s.ValorPropuesto);
            if (idBloque is null || fecha is null) continue;
            var clase = await db.BloquesHorarios.AsNoTracking().Where(b => b.IdBloque == idBloque)
                .Select(b => b.AsignacionDocente.Paralelo.Curso.Nombre + " " + b.AsignacionDocente.Paralelo.Letra + " - " + b.AsignacionDocente.Materia.Nombre)
                .FirstOrDefaultAsync(ct) ?? $"Bloque {idBloque}";
            resultado.Add(new SolicitudTardia(s.IdSolicitud, idBloque.Value, fecha.Value, clase, s.Motivo, s.Estado,
                s.IdSesionClase != null, s.FechaSolicitud));
        }
        return resultado;
    }

    /// <summary>Interpreta <c>idBloque=5;fecha=2026-12-02</c>; devuelve nulos si el valor no tiene ese formato.</summary>
    public static (int? IdBloque, DateOnly? Fecha) Interpretar(string? valor)
    {
        var m = PatronSolicitud().Match(valor ?? string.Empty);
        if (!m.Success) return (null, null);
        return DateOnly.TryParseExact(m.Groups[2].Value, "yyyy-MM-dd", out var fecha)
            ? (int.Parse(m.Groups[1].Value), fecha)
            : (null, null);
    }

    // ---------- Auxiliares ----------

    private Task<SolicitudAutorizacion?> SolicitudAprobadaAsync(int idUsuario, int idBloque, DateOnly fecha, CancellationToken ct)
    {
        var valor = ValorSolicitud(idBloque, fecha);
        return db.Solicitudes.Where(s => s.Tipo == "AsistenciaTardia" && s.IdUsuarioSolicitante == idUsuario
            && s.Estado == "Aprobada" && s.IdSesionClase == null && s.ValorPropuesto == valor)
            .OrderBy(s => s.IdSolicitud).FirstOrDefaultAsync(ct);
    }

    private async Task<ClaseVista> ClaseDelProfesorAsync(int idPersona, int idBloque, CancellationToken ct)
    {
        var gestion = await contexto.GestionVigenteAsync(ct);
        return await db.BloquesHorarios.AsNoTracking()
            .Where(b => b.IdBloque == idBloque && b.AsignacionDocente.IdDocente == idPersona
                        && b.AsignacionDocente.Estado == "Vigente" && b.AsignacionDocente.IdGestion == gestion.IdGestion)
            .Select(b => new ClaseVista(b.IdBloque, b.IdAsignacionDocente,
                b.AsignacionDocente.Paralelo.Curso.Nombre + " " + b.AsignacionDocente.Paralelo.Letra,
                b.AsignacionDocente.Materia.Nombre, b.Espacio != null ? b.Espacio.Nombre : null,
                b.DiaSemana, b.HoraInicio, b.HoraFin)).FirstOrDefaultAsync(ct)
            ?? throw new ErrorNegocio("Esa clase no está asignada a su horario.");
    }

    private static DayOfWeek DayOfWeekDe(int dia) => dia == 7 ? DayOfWeek.Sunday : (DayOfWeek)dia;
}
