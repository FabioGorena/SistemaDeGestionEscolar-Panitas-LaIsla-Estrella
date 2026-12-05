using Estrella.Application.Prestamos;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Pages.Estrella.Historial;

public sealed class GeneralModel(ConsultaHistorial consulta) : HistorialPaginaModel(consulta)
{
    public override bool Personal => false;

    public Task<IActionResult> OnGetAsync(FiltroHistorial filtro, int? idPrestamo, CancellationToken ct) =>
        CargarAsync(filtro, idPrestamo, null, ct);
}
