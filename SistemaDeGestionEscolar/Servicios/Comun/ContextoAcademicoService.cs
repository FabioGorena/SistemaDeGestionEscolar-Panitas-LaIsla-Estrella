using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;

namespace SistemaDeGestionEscolar.Servicios.Comun;

/// <summary>Una asignación vigente del profesor: curso + paralelo + materia en la gestión en curso.</summary>
public record AsignacionInfo(int IdAsignacionDocente, int IdMateria, int IdParalelo, int IdGestion,
    string Curso, string Letra, string Materia)
{
    public string Etiqueta => $"{Curso} {Letra} - {Materia}";
    public string Grupo => $"{Curso} {Letra}";
}

/// <summary>Consultas académicas compartidas por los casos de uso (gestión vigente, asignaciones, inscritos).</summary>
public class ContextoAcademicoService(GestionEscolarContext db)
{
    public const string MensajeSinAsignaciones =
        "No tiene cursos ni materias asignados en la gestión vigente, por lo que no puede continuar.";

    public async Task<GestionAcademica> GestionVigenteAsync(CancellationToken ct = default) =>
        await db.Gestiones.AsNoTracking().Where(g => g.Estado == "EnCurso").OrderByDescending(g => g.Anio).FirstOrDefaultAsync(ct)
        ?? throw new ErrorNegocio("No hay una gestión académica en curso.");

    private IQueryable<AsignacionInfo> ConsultaAsignaciones(IQueryable<AsignacionDocente> origen) =>
        origen.OrderBy(a => a.Paralelo.Curso.Grado).ThenBy(a => a.Paralelo.Letra).ThenBy(a => a.Materia.Nombre)
            .Select(a => new AsignacionInfo(a.IdAsignacionDocente, a.IdMateria, a.IdParalelo, a.IdGestion,
                a.Paralelo.Curso.Nombre, a.Paralelo.Letra, a.Materia.Nombre));

    /// <summary>Asignaciones vigentes del profesor en la gestión en curso (puede ser una lista vacía).</summary>
    public async Task<List<AsignacionInfo>> AsignacionesDelDocenteAsync(int idPersona, CancellationToken ct = default)
    {
        var gestion = await GestionVigenteAsync(ct);
        return await ConsultaAsignaciones(db.AsignacionesDocentes.AsNoTracking()
            .Where(a => a.IdDocente == idPersona && a.Estado == "Vigente" && a.IdGestion == gestion.IdGestion)).ToListAsync(ct);
    }

    /// <summary>Como la anterior, pero lanza ErrorNegocio si el profesor no tiene asignaciones.</summary>
    public async Task<List<AsignacionInfo>> RequerirAsignacionesAsync(int idPersona, CancellationToken ct = default)
    {
        var lista = await AsignacionesDelDocenteAsync(idPersona, ct);
        if (lista.Count == 0) throw new ErrorNegocio(MensajeSinAsignaciones);
        return lista;
    }

    /// <summary>Devuelve la asignación solo si pertenece al profesor y está vigente; si no, ErrorNegocio.</summary>
    public async Task<AsignacionInfo> AsignacionPropiaAsync(int idPersona, int idAsignacion, CancellationToken ct = default)
    {
        var lista = await AsignacionesDelDocenteAsync(idPersona, ct);
        return lista.FirstOrDefault(a => a.IdAsignacionDocente == idAsignacion)
            ?? throw new ErrorNegocio("No dicta esa materia en ese curso, por lo que no puede operar sobre ella.");
    }

    /// <summary>Estudiantes con inscripción activa en el paralelo y la gestión, ordenados por apellidos.</summary>
    public Task<List<Inscripcion>> InscritosActivosAsync(int idParalelo, int idGestion, CancellationToken ct = default) =>
        db.Inscripciones.AsNoTracking().Include(i => i.Estudiante).ThenInclude(e => e.Persona)
            .Where(i => i.IdParalelo == idParalelo && i.IdGestion == idGestion && i.Estado == "Activa")
            .OrderBy(i => i.Estudiante.Persona.Apellidos).ThenBy(i => i.Estudiante.Persona.Nombres)
            .ToListAsync(ct);

    public async Task<string> NombreDeUsuarioAsync(int idUsuario, CancellationToken ct = default) =>
        await db.Usuarios.Where(u => u.IdUsuario == idUsuario)
            .Select(u => u.Persona != null ? u.Persona.Nombres + " " + u.Persona.Apellidos : u.NombreUsuario)
            .FirstOrDefaultAsync(ct) ?? "Usuario desconocido";
}
