using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Calificaciones;

public record FilaRendimiento(string Estudiante, string Paralelo, decimal Promedio)
{
    public const int MinimoAprobacion = 51;
    public bool Aprobado => Promedio >= MinimoAprobacion;
    public string Estado => Aprobado ? "Aprobado" : "Reprobado";
}

public record OpcionRendimiento(int Asignacion, int Gestion, int Anio, int Curso, string NombreCurso,
    int Paralelo, string Letra, int Materia, string NombreMateria);
public record PromedioRendimiento(string Nombre, decimal Promedio);
public record ComparativaRendimiento(string Paralelo, int Estudiantes, int Aprobados, decimal Promedio);
public record ReporteRendimiento(string Curso, string Materia, string Periodo, List<FilaRendimiento> Filas,
    List<PromedioRendimiento> Materias, List<ComparativaRendimiento> Paralelos, decimal? Asistencia)
{
    public int Aprobados => Filas.Count(f => f.Aprobado);
    public int Reprobados => Filas.Count - Aprobados;
    public decimal Promedio => Filas.Average(f => f.Promedio);
    public decimal PorcentajeAprobados => 100m * Aprobados / Filas.Count;
}

public class ReporteRendimientoService(GestionEscolarContext db, UsuarioActual usuario)
{
    public async Task<List<OpcionRendimiento>> OpcionesAsync(CancellationToken ct)
    {
        var consulta = db.AsignacionesDocentes.AsNoTracking();
        if (usuario.EsProfesor && usuario.IdPersona is int docente)
            consulta = consulta.Where(a => a.IdDocente == docente && a.Estado == "Vigente");
        else if (!usuario.EsDirector)
            throw new ErrorNegocio("No tiene acceso a los reportes de rendimiento.");

        return await consulta.OrderByDescending(a => a.Gestion.Anio).ThenBy(a => a.Paralelo.Curso.Grado)
            .ThenBy(a => a.Paralelo.Letra).ThenBy(a => a.Materia.Nombre)
            .Select(a => new OpcionRendimiento(a.IdAsignacionDocente, a.IdGestion, a.Gestion.Anio,
                a.Paralelo.IdCurso, a.Paralelo.Curso.Nombre, a.IdParalelo, a.Paralelo.Letra, a.IdMateria, a.Materia.Nombre))
            .ToListAsync(ct);
    }

    public Task<List<ItemSeleccion>> PeriodosAsync(int gestion, CancellationToken ct) =>
        db.Periodos.AsNoTracking().Where(p => p.IdGestion == gestion).OrderByDescending(p => p.Estado == "Abierto")
            .ThenByDescending(p => p.Numero).Select(p => new ItemSeleccion(p.IdPeriodo, p.Nombre)).ToListAsync(ct);

    public async Task<ReporteRendimiento> GenerarAsync(int gestion, int idPeriodo, int curso, int? paralelo, int? materia,
        CancellationToken ct)
    {
        var opciones = (await OpcionesAsync(ct)).Where(a => a.Gestion == gestion && a.Curso == curso
            && (paralelo == null || a.Paralelo == paralelo) && (materia == null || a.Materia == materia)).ToList();
        if (opciones.Count == 0)
            throw new ErrorNegocio("El curso, paralelo o materia seleccionados no están disponibles para su usuario.");

        var periodo = await db.Periodos.AsNoTracking()
            .SingleOrDefaultAsync(p => p.IdPeriodo == idPeriodo && p.IdGestion == gestion, ct)
            ?? throw new ErrorNegocio("El periodo no corresponde a la gestión seleccionada.");
        var permitidas = opciones.Select(a => a.Asignacion).ToArray();
        var acumulados = await db.Calificaciones.AsNoTracking()
            .Where(c => permitidas.Contains(c.IdAsignacionDocente) && c.IdPeriodo == idPeriodo && c.Estado == "Publicada"
                && c.Inscripcion.IdParalelo == c.AsignacionDocente.IdParalelo && c.Inscripcion.IdGestion == gestion)
            .GroupBy(c => new
            {
                c.IdInscripcion, c.AsignacionDocente.IdMateria, Materia = c.AsignacionDocente.Materia.Nombre,
                Paralelo = c.Inscripcion.Paralelo.Letra, c.Inscripcion.Estudiante.Persona.Apellidos, c.Inscripcion.Estudiante.Persona.Nombres
            })
            .Select(g => new
            {
                g.Key, Total = g.Sum(c => c.Nota * c.TipoEvaluacion.Ponderacion),
                Peso = g.Sum(c => c.TipoEvaluacion.Ponderacion)
            }).ToListAsync(ct);
        var notas = acumulados.Where(n => n.Peso > 0)
            .Select(n => new { n.Key, Promedio = Redondear(n.Total / n.Peso) }).ToList();
        var filas = notas.GroupBy(n => new { n.Key.IdInscripcion, n.Key.Apellidos, n.Key.Nombres, n.Key.Paralelo })
            .OrderBy(g => g.Key.Apellidos).ThenBy(g => g.Key.Nombres)
            .Select(g => new FilaRendimiento($"{g.Key.Apellidos}, {g.Key.Nombres}", g.Key.Paralelo,
                Redondear(g.Average(n => n.Promedio)))).ToList();
        var materias = notas.GroupBy(n => new { n.Key.IdMateria, n.Key.Materia })
            .Select(g => new PromedioRendimiento(g.Key.Materia, Redondear(g.Average(n => n.Promedio))))
            .OrderByDescending(m => m.Promedio).ToList();
        var paralelos = filas.GroupBy(f => f.Paralelo).OrderBy(g => g.Key)
            .Select(g => new ComparativaRendimiento(g.Key, g.Count(), g.Count(f => f.Aprobado),
                Redondear(g.Average(f => f.Promedio)))).ToList();
        var asistencia = await db.Asistencias.AsNoTracking().Where(a =>
                permitidas.Contains(a.SesionClase.Bloque.IdAsignacionDocente) && a.Inscripcion.IdGestion == gestion
                && a.Inscripcion.IdParalelo == a.SesionClase.Bloque.AsignacionDocente.IdParalelo
                && a.SesionClase.Fecha >= periodo.FechaInicio && a.SesionClase.Fecha <= periodo.FechaFin
                && a.SesionClase.Estado != "Anulada")
            .AverageAsync(a => (decimal?)(a.Estado == "Falta" ? 0 : 100), ct);
        return new ReporteRendimiento(opciones[0].NombreCurso, materia.HasValue ? opciones[0].NombreMateria : "Todas las materias",
            periodo.Nombre, filas, materias, paralelos, asistencia);
    }

    private static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
