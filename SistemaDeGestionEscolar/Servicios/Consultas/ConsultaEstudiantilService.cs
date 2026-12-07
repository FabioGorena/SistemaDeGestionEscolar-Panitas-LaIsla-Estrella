using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;
using SistemaDeGestionEscolar.Servicios.Tareas;

namespace SistemaDeGestionEscolar.Servicios.Consultas;

public record CursoEstudiantil(int IdInscripcion, int IdParalelo, int IdGestion, string Curso);
public record BloqueSemanal(byte Dia, TimeOnly Inicio, TimeOnly Fin, string Materia, string? Aula);
public record TareaEstudiante(int Id, string Titulo, string Materia, DateTime Limite, string? EstadoEntrega);
public record AgendaEstudiante(CursoEstudiantil? Curso, List<BloqueSemanal> Horario, List<TareaEstudiante> Tareas);
public record AdjuntoTarea(int Id, string Nombre);
public record DetalleTareaEstudiante(TareaEstudiante Tarea, string? Descripcion, List<AdjuntoTarea> Adjuntos);
public record EstudianteVinculado(int Id, string Nombre);
public record PeriodoConsulta(int Id, string Nombre, DateOnly Inicio, DateOnly Fin);
public record NotaEstudiantil(string Materia, string Evaluacion, decimal Nota);
public record AsistenciaEstudiantil(DateOnly Fecha, string Materia, string Estado, bool Justificado);
public record ConsultaAcademica(List<EstudianteVinculado> Estudiantes, int? IdEstudiante, CursoEstudiantil? Curso,
    List<PeriodoConsulta> Periodos, int? IdPeriodo, List<NotaEstudiantil> Notas, List<AsistenciaEstudiantil> Asistencia);

public class ConsultaEstudiantilService(GestionEscolarContext db, IReloj reloj, IAlmacenArchivos almacen)
{
    public async Task<AgendaEstudiante> ConsultarAgendaAsync(int estudiante, CancellationToken ct)
    {
        var inscripciones = InscripcionVigente(estudiante);
        var curso = await CursoAsync(inscripciones, ct);
        if (curso is null) return new AgendaEstudiante(null, [], []);

        var hoy = reloj.Hoy;
        var horario = await db.BloquesHorarios.AsNoTracking()
            .Where(b => b.AsignacionDocente.IdParalelo == curso.IdParalelo && b.AsignacionDocente.IdGestion == curso.IdGestion
                && b.AsignacionDocente.Estado == "Vigente" && b.AsignacionDocente.FechaInicio <= hoy
                && (b.AsignacionDocente.FechaFin == null || b.AsignacionDocente.FechaFin >= hoy))
            .OrderBy(b => b.DiaSemana).ThenBy(b => b.HoraInicio).ThenBy(b => b.AsignacionDocente.Materia.Nombre)
            .Select(b => new BloqueSemanal(b.DiaSemana, b.HoraInicio, b.HoraFin, b.AsignacionDocente.Materia.Nombre,
                b.Espacio == null ? null : b.Espacio.Nombre)).ToListAsync(ct);
        var tareas = await TareasVisibles(inscripciones).OrderBy(t => t.FechaEntrega).ThenBy(t => t.IdTarea)
            .Select(t => new TareaEstudiante(t.IdTarea, t.Titulo, t.AsignacionDocente.Materia.Nombre, t.FechaEntrega,
                db.EntregasTareas.Where(e => e.IdTarea == t.IdTarea && e.IdInscripcion == curso.IdInscripcion)
                    .Select(e => e.EstadoEntrega).FirstOrDefault())).ToListAsync(ct);
        return new AgendaEstudiante(curso, horario, tareas);
    }

    public async Task<DetalleTareaEstudiante?> ConsultarTareaAsync(int estudiante, int idTarea, CancellationToken ct)
    {
        var inscripciones = InscripcionVigente(estudiante);
        var tarea = await TareasVisibles(inscripciones).Where(t => t.IdTarea == idTarea)
            .Select(t => new
            {
                t.Titulo, t.Descripcion, t.FechaEntrega, t.AsignacionDocente.Materia.Nombre,
                Estado = db.EntregasTareas.Where(e => e.IdTarea == t.IdTarea
                        && inscripciones.Any(i => i.IdInscripcion == e.IdInscripcion))
                    .Select(e => e.EstadoEntrega).FirstOrDefault()
            }).SingleOrDefaultAsync(ct);
        if (tarea is null) return null;

        var adjuntos = await AdjuntosValidos().Where(a => a.IdTarea == idTarea).OrderBy(a => a.IdArchivo)
            .Select(a => new AdjuntoTarea(a.IdArchivo, a.Nombre)).ToListAsync(ct);
        return new DetalleTareaEstudiante(new TareaEstudiante(idTarea, tarea.Titulo, tarea.Nombre, tarea.FechaEntrega, tarea.Estado),
            tarea.Descripcion, adjuntos);
    }

    public async Task<AdjuntoDescarga?> DescargarTareaAsync(int estudiante, int idTarea, int idArchivo, CancellationToken ct)
    {
        var visibles = TareasVisibles(InscripcionVigente(estudiante));
        var archivo = await AdjuntosValidos()
            .Where(a => a.IdArchivo == idArchivo && a.IdTarea == idTarea && visibles.Any(t => t.IdTarea == a.IdTarea))
            .Select(a => new { a.Nombre, a.Formato, a.Ruta }).SingleOrDefaultAsync(ct);
        if (archivo is null) return null;

        var flujo = almacen.Abrir(archivo.Ruta);
        return flujo is null ? null : new AdjuntoDescarga(flujo, archivo.Nombre, Formato.TipoContenido(archivo.Formato));
    }

    public async Task<ConsultaAcademica?> ConsultarNotasAsync(int persona, bool esTutor, int? idEstudiante, int? idPeriodo,
        CancellationToken ct)
    {
        List<EstudianteVinculado> vinculados = esTutor
            ? await db.EstudiantesTutores.AsNoTracking().Where(v => v.IdTutor == persona)
                .OrderBy(v => v.Estudiante.Persona.Apellidos).ThenBy(v => v.Estudiante.Persona.Nombres).ThenBy(v => v.IdEstudiante)
                .Select(v => new EstudianteVinculado(v.IdEstudiante,
                    v.Estudiante.Persona.Nombres + " " + v.Estudiante.Persona.Apellidos)).ToListAsync(ct)
            : [];
        if (idEstudiante is int id && (esTutor ? vinculados.All(v => v.Id != id) : id != persona)) return null;

        var elegido = esTutor ? idEstudiante ?? vinculados.FirstOrDefault()?.Id : persona;
        var curso = elegido is int estudiante ? await CursoAsync(InscripcionVigente(estudiante), ct) : null;
        if (curso is null) return new ConsultaAcademica(vinculados, elegido, null, [], null, [], []);

        var periodos = await db.Periodos.AsNoTracking().Where(p => p.IdGestion == curso.IdGestion)
            .OrderByDescending(p => p.Numero)
            .Select(p => new PeriodoConsulta(p.IdPeriodo, p.Nombre, p.FechaInicio, p.FechaFin)).ToListAsync(ct);
        var hoy = reloj.Hoy;
        var periodo = idPeriodo is int idSeleccionado ? periodos.Find(p => p.Id == idSeleccionado)
            : periodos.Find(p => p.Inicio <= hoy && p.Fin >= hoy) ?? periodos.FirstOrDefault();
        if (periodo is null)
            return idPeriodo is null ? new ConsultaAcademica(vinculados, elegido, curso, periodos, null, [], []) : null;

        var notas = await db.Calificaciones.AsNoTracking()
            .Where(c => c.IdInscripcion == curso.IdInscripcion && c.IdPeriodo == periodo.Id && c.Estado == "Publicada"
                && c.AsignacionDocente.IdParalelo == curso.IdParalelo && c.AsignacionDocente.IdGestion == curso.IdGestion)
            .OrderBy(c => c.AsignacionDocente.Materia.Nombre).ThenBy(c => c.FechaRegistro).ThenBy(c => c.IdCalificacion)
            .Select(c => new NotaEstudiantil(c.AsignacionDocente.Materia.Nombre, c.Descripcion, c.Nota)).ToListAsync(ct);
        List<AsistenciaEstudiantil> asistencia = esTutor
            ? await db.Asistencias.AsNoTracking()
                .Where(a => a.IdInscripcion == curso.IdInscripcion && a.SesionClase.Fecha >= periodo.Inicio
                    && a.SesionClase.Fecha <= periodo.Fin && a.SesionClase.Bloque.AsignacionDocente.IdParalelo == curso.IdParalelo
                    && a.SesionClase.Bloque.AsignacionDocente.IdGestion == curso.IdGestion)
                .OrderByDescending(a => a.SesionClase.Fecha).ThenBy(a => a.SesionClase.Bloque.HoraInicio)
                .Select(a => new AsistenciaEstudiantil(a.SesionClase.Fecha,
                    a.SesionClase.Bloque.AsignacionDocente.Materia.Nombre, a.Estado, a.Justificado)).ToListAsync(ct)
            : [];
        return new ConsultaAcademica(vinculados, elegido, curso, periodos, periodo.Id, notas, asistencia);
    }

    private IQueryable<Inscripcion> InscripcionVigente(int estudiante) =>
        db.Inscripciones.AsNoTracking().Where(i => i.IdEstudiante == estudiante && i.Estado == "Activa"
            && i.IdGestion == db.Gestiones.Where(g => g.Estado == "EnCurso").OrderByDescending(g => g.Anio)
                .Select(g => g.IdGestion).FirstOrDefault());

    private static Task<CursoEstudiantil?> CursoAsync(IQueryable<Inscripcion> inscripciones, CancellationToken ct) =>
        inscripciones.Select(i => new CursoEstudiantil(i.IdInscripcion, i.IdParalelo, i.IdGestion,
            i.Paralelo.Curso.Nombre + " " + i.Paralelo.Letra)).SingleOrDefaultAsync(ct);

    private IQueryable<Tarea> TareasVisibles(IQueryable<Inscripcion> inscripciones)
    {
        var ahora = reloj.Ahora;
        return db.Tareas.AsNoTracking().Where(t => (t.Estado == "Publicada" || t.Estado == "Cerrada")
            && t.FechaPublicacion <= ahora && inscripciones.Any(i => i.IdParalelo == t.AsignacionDocente.IdParalelo
                && i.IdGestion == t.AsignacionDocente.IdGestion));
    }

    private IQueryable<ArchivoAdjunto> AdjuntosValidos() => db.ArchivosAdjuntos.AsNoTracking()
        .Where(a => a.TamanoBytes > 0 && a.TamanoBytes <= AlmacenArchivos.TamanoMaximoBytes
            && AsignacionTareaService.ExtensionesPermitidas.Contains(a.Formato));
}
