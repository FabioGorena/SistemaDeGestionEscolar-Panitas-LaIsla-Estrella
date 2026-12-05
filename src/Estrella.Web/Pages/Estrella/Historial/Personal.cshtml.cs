using Estrella.Application.Prestamos;
using Estrella.Web.Seguridad;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Pages.Estrella.Historial;

public sealed class PersonalModel(ConsultaHistorial consulta) : HistorialPaginaModel(consulta)
{
    public override bool Personal => true;

    public async Task<IActionResult> OnGetAsync(FiltroHistorial filtro, int? idPrestamo, CancellationToken ct) =>
        SesionCookie.PersonaDe(User) is int persona
            ? await CargarAsync(filtro, idPrestamo, persona, ct)
            : Forbid();
}
