using Estrella.Application;
using Estrella.Application.Gestion;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.ViewComponents;

public sealed class TopbarViewComponent(IGestionAcademica gestion) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string titulo, string? seccion)
    {
        string etiquetaGestion;
        try
        {
            var anio = await gestion.ObtenerAnioVigenteAsync(HttpContext.RequestAborted);
            etiquetaGestion = anio is int valor ? $"Gestión {valor}" : "Sin gestión vigente";
        }
        catch (DatosNoDisponiblesException)
        {
            etiquetaGestion = "Gestión no disponible";
        }

        return View("/Pages/Shared/_Topbar.cshtml", new BarraSuperior(titulo, seccion, etiquetaGestion));
    }
}
