using Estrella.Application;
using Estrella.Application.Acceso;
using Estrella.Application.Alertas;
using Estrella.Application.Gestion;
using Estrella.Web.Seguridad;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.ViewComponents;

public sealed class TopbarViewComponent(IGestionAcademica gestion, ControlAlertas alertas) : ViewComponent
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

        int? noLeidas = null;
        if (HttpContext.User.IsInRole(RolesEstrella.Estudiante) && SesionCookie.PersonaDe(HttpContext.User) is int idPersona)
        {
            try
            {
                noLeidas = await alertas.ContarNoLeidasAsync(idPersona, HttpContext.RequestAborted);
            }
            catch (DatosNoDisponiblesException)
            {
                // La cabecera conserva el acceso al centro aunque su contador no se pueda consultar.
            }
        }

        return View("/Pages/Shared/_Topbar.cshtml", new BarraSuperior(titulo, seccion, etiquetaGestion, noLeidas));
    }
}
