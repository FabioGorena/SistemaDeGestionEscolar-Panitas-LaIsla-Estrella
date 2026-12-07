using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Autorizaciones;
using SistemaDeGestionEscolar.Servicios.Calificaciones;

namespace SistemaDeGestionEscolar.Pages;

public record PromedioMateria(string Nombre, decimal Promedio);
public record ResumenAcademico(int Gestion, string Periodo, int Inscritos, decimal? Promedio, decimal? Asistencia,
    int Aprobados, int Reprobados, int Entregas, List<PromedioMateria> Materias, List<SolicitudVista> Solicitudes);

public class IndexModel(UsuarioActual usuario, SolicitudAutorizacionService solicitudes, GestionEscolarContext db) : PaginaBase
{
    public UsuarioActual Usuario => usuario;
    public int Pendientes { get; private set; }
    public ResumenAcademico? Resumen { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        if (!usuario.EsDirector) return;

        Pendientes = await solicitudes.ContarPendientesAsync(ct);
        var gestion = await db.Gestiones.AsNoTracking().Where(g => g.Estado == "EnCurso")
            .OrderByDescending(g => g.Anio).FirstOrDefaultAsync(ct);
        if (gestion is null) return;
        var periodo = await db.Periodos.AsNoTracking().Where(p => p.IdGestion == gestion.IdGestion)
            .OrderByDescending(p => p.Estado == "Abierto").ThenByDescending(p => p.Numero).FirstOrDefaultAsync(ct);
        if (periodo is null) return;

        var inscritos = await db.Inscripciones.CountAsync(i => i.IdGestion == gestion.IdGestion && i.Estado == "Activa", ct);
        var notas = db.PromediosMateriaPeriodo.AsNoTracking()
            .Where(n => n.IdPeriodo == periodo.IdPeriodo && n.Promedio.HasValue);
        var promedio = await notas.AverageAsync(n => n.Promedio, ct);
        var aprobados = await notas.CountAsync(n => n.Promedio >= FilaRendimiento.MinimoAprobacion, ct);
        var reprobados = await notas.CountAsync(n => n.Promedio < FilaRendimiento.MinimoAprobacion, ct);
        var materias = await (from nota in notas
                              join materia in db.Materias.AsNoTracking() on nota.IdMateria equals materia.IdMateria
                              group nota by materia.Nombre into grupo
                              orderby grupo.Key
                              select new PromedioMateria(grupo.Key, grupo.Average(n => n.Promedio) ?? 0)).ToListAsync(ct);
        var asistenciaPeriodo = db.Asistencias.AsNoTracking().Where(a => a.Inscripcion.IdGestion == gestion.IdGestion
            && a.SesionClase.Fecha >= periodo.FechaInicio && a.SesionClase.Fecha <= periodo.FechaFin
            && a.SesionClase.Estado != "Anulada");
        var asistencia = await asistenciaPeriodo.AverageAsync(a => (decimal?)(a.Estado == "Falta" ? 0 : 100), ct);
        var inicio = periodo.FechaInicio.ToDateTime(TimeOnly.MinValue);
        var fin = periodo.FechaFin.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var entregas = await db.EntregasTareas.CountAsync(e => e.Inscripcion.IdGestion == gestion.IdGestion
            && e.FechaEntrega >= inicio && e.FechaEntrega < fin && e.IdCalificacion == null && e.Tarea.EsCalificada
            && (e.EstadoEntrega == "Entregado" || e.EstadoEntrega == "FueraDePlazo"), ct);
        var recientes = await solicitudes.ListarAsync(null, null, 5, ct);
        Resumen = new ResumenAcademico(gestion.Anio, periodo.Nombre, inscritos, promedio, asistencia,
            aprobados, reprobados, entregas, materias, recientes);
    }
}
