using System.Data.Common;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Servicios.Calificaciones;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages.Reportes;

public class RendimientoModel(ReporteRendimientoService reportes, IReloj reloj, ILogger<RendimientoModel> logger) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? Asignacion { get; set; }
    [BindProperty(SupportsGet = true)] public int? Gestion { get; set; }
    [BindProperty(SupportsGet = true)] public int? Periodo { get; set; }
    [BindProperty(SupportsGet = true)] public int? Curso { get; set; }
    [BindProperty(SupportsGet = true)] public int? Paralelo { get; set; }
    [BindProperty(SupportsGet = true)] public int? Materia { get; set; }
    public List<ItemSeleccion> Gestiones { get; private set; } = [];
    public List<ItemSeleccion> Periodos { get; private set; } = [];
    public List<ItemSeleccion> Cursos { get; private set; } = [];
    public List<ItemSeleccion> Paralelos { get; private set; } = [];
    public List<ItemSeleccion> Materias { get; private set; } = [];
    public ReporteRendimiento? Reporte { get; private set; }
    public DateOnly FechaConsulta => reloj.Hoy;
    public string? Anio => Gestiones.Find(g => g.Id == Gestion)?.Texto;

    public Task OnGetAsync(CancellationToken ct) => CargarAsync(ct);

    public async Task<IActionResult> OnGetCsvAsync(CancellationToken ct)
    {
        await CargarAsync(ct);
        if (Reporte is not { Filas.Count: > 0 } reporte) return Page();
        var csv = new StringBuilder("Curso,Materia,Periodo,Estudiante,Paralelo,Promedio,Estado\r\n");
        foreach (var fila in reporte.Filas)
        {
            csv.AppendJoin(',', Celda(reporte.Curso), Celda(reporte.Materia), Celda(reporte.Periodo),
                Celda(fila.Estudiante), Celda(fila.Paralelo), Formato.Nota(fila.Promedio), fila.Estado).Append("\r\n");
        }
        Response.Headers.CacheControl = "no-store";
        return File(Encoding.UTF8.GetBytes("\uFEFF" + csv), "text/csv; charset=utf-8", "reporte-rendimiento.csv");
    }

    private async Task CargarAsync(CancellationToken ct)
    {
        try
        {
            await IntentarAsync(async () =>
            {
                var opciones = await reportes.OpcionesAsync(ct);
                Gestiones = opciones.DistinctBy(o => o.Gestion).Select(o => new ItemSeleccion(o.Gestion, o.Anio.ToString())).ToList();
                if (Gestiones.Count == 0) throw new ErrorNegocio("No hay asignaciones disponibles para generar el reporte.");
                if (Asignacion is int id)
                {
                    var anterior = opciones.Find(o => o.Asignacion == id)
                        ?? throw new ErrorNegocio("El curso y la materia seleccionados no están disponibles para su usuario.");
                    Gestion = anterior.Gestion;
                    Curso = anterior.Curso;
                    Paralelo = anterior.Paralelo;
                    Materia = anterior.Materia;
                }
                Gestion ??= Gestiones[0].Id;
                if (!Gestiones.Any(g => g.Id == Gestion)) throw new ErrorNegocio("La gestión seleccionada no está disponible.");
                var deGestion = opciones.Where(o => o.Gestion == Gestion).ToList();
                Periodos = await reportes.PeriodosAsync(Gestion.Value, ct);
                Cursos = deGestion.DistinctBy(o => o.Curso).Select(o => new ItemSeleccion(o.Curso, o.NombreCurso)).ToList();
                var deCurso = deGestion.Where(o => o.Curso == Curso).ToList();
                Paralelos = deCurso.DistinctBy(o => o.Paralelo).Select(o => new ItemSeleccion(o.Paralelo, o.Letra)).ToList();
                Materias = deCurso.Where(o => Paralelo == null || o.Paralelo == Paralelo).DistinctBy(o => o.Materia)
                    .Select(o => new ItemSeleccion(o.Materia, o.NombreMateria)).ToList();
                if (Curso is int curso && Periodo is int periodo)
                    Reporte = await reportes.GenerarAsync(Gestion.Value, periodo, curso, Paralelo, Materia, ct);
            });
        }
        catch (Exception ex) when (ex is DbException or TimeoutException)
        {
            logger.LogError(ex, "Error al generar reporte de rendimiento");
            MensajeError = "No se pudo generar el reporte. Vuelva a intentar.";
        }
    }

    private static string Celda(string valor)
    {
        var inicio = valor.TrimStart();
        if (inicio.Length > 0 && "=+-@".Contains(inicio[0])) valor = "'" + valor;
        return "\"" + valor.Replace("\"", "\"\"") + "\"";
    }
}
