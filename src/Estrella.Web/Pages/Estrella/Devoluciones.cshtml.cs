using Estrella.Application.Biblioteca;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Pages.Estrella;

public sealed class DevolucionesModel(ControlBiblioteca biblioteca) : BibliotecaPaginaModel
{
    public PrestamoBiblioteca? Prestamo { get; private set; }
    public int? Busqueda { get; private set; }
    public IReadOnlyList<OpcionPrestamo> Prestamos { get; private set; } = [];
    public IReadOnlyList<UnidadPrestada> Pendientes { get; private set; } = [];
    public List<Recepcion> Unidades { get; private set; } = [];
    public List<Recepcion> Reportes { get; private set; } = [];
    public bool AbrirReporte { get; private set; }
    public bool FueraDePlazo => Prestamo is { } prestamo && biblioteca.Ahora > prestamo.FechaPrevista;

    public Task OnGetAsync(int? idPrestamo, int? buscar, CancellationToken ct) => CargarAsync(buscar ?? idPrestamo, ct);

    public Task<IActionResult> OnPostAsync(int idPrestamo, [Bind(Prefix = "Unidades")] List<Recepcion> unidades,
        CancellationToken ct) => ProcesarAsync(idPrestamo, unidades, soloPerdidas: false, ct);

    public Task<IActionResult> OnPostReportarAsync(int idPrestamo, [Bind(Prefix = "Reportes")] List<Recepcion> reportes,
        CancellationToken ct) => ProcesarAsync(idPrestamo, reportes, soloPerdidas: true, ct);

    private async Task<IActionResult> ProcesarAsync(int idPrestamo, List<Recepcion> seleccion, bool soloPerdidas,
        CancellationToken ct)
    {
        if (!PuedeOperar)
            return Forbid();

        if (await GuardarAsync(() => soloPerdidas
                ? biblioteca.ReportarPerdidasAsync(Operador, idPrestamo, seleccion, ct)
                : biblioteca.DevolverAsync(Operador, idPrestamo, seleccion, ct),
                soloPerdidas ? "Se guardó el reporte de pérdida o robo." : "Se registró la recepción de los ejemplares."))
            return RedirectToPage(new { idPrestamo });

        AbrirReporte = soloPerdidas;
        await CargarAsync(idPrestamo, ct);
        var porUnidad = seleccion.ToLookup(u => u.Id);
        var borrador = Pendientes.Select(u => porUnidad[u.Id].FirstOrDefault() ?? new Recepcion(u.Id, null, null)).ToList();
        if (soloPerdidas)
            Reportes = borrador;
        else
            Unidades = borrador;

        // Al recargar, otro operador puede haber procesado unidades y cambiado los índices.
        var prefijo = soloPerdidas ? "Reportes[" : "Unidades[";
        var claves = ModelState.Keys.Where(k => k.StartsWith(prefijo, StringComparison.Ordinal)).ToArray();
        if (claves.Any(clave => ModelState[clave]!.Errors.Count > 0))
            ModelState.AddModelError(string.Empty, "Revisa los valores enviados para cada ejemplar.");
        foreach (var clave in claves)
            ModelState.Remove(clave);
        return Page();
    }

    private async Task CargarAsync(int? id, CancellationToken ct)
    {
        Busqueda = id;
        Prestamos = await ConsultarAsync(() => biblioteca.PrestamosAsync(Operador, false, ct)) ?? [];
        if (id is null && ModelState.IsValid)
            return;
        if (id is null or <= 0)
        {
            ModelState.AddModelError(string.Empty, "Selecciona un préstamo de la lista.");
            return;
        }

        Prestamo = await ConsultarAsync(() => biblioteca.BuscarAsync(Operador, id.Value, ct));
        if (Prestamo is null)
        {
            if (ErrorConsulta is null)
                ModelState.AddModelError(string.Empty, "No se encontró el préstamo indicado.");
            return;
        }

        Pendientes = Prestamo.Unidades.Where(u => u.IdIncidencia is null).ToArray();
        Unidades = Pendientes.Select(u => new Recepcion(u.Id, null, null)).ToList();
        Reportes = Pendientes.Select(u => new Recepcion(u.Id, null, null)).ToList();
    }
}
