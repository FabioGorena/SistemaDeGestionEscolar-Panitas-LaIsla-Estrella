using Estrella.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Estrella.Web.ViewModels;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class ConsultaPaginaModel : PageModel
{
    public PanelEstado? ErrorConsulta { get; protected set; }

    protected bool Validar(Dictionary<string, string[]> errores)
    {
        foreach (var (campo, mensajes) in errores)
            foreach (var mensaje in mensajes)
                ModelState.AddModelError(campo, mensaje);

        if (ModelState.IsValid)
            return true;

        Response.StatusCode = StatusCodes.Status400BadRequest;
        return false;
    }

    protected async Task<T?> ConsultarAsync<T>(Func<Task<T>> operacion) where T : class?
    {
        try
        {
            return await operacion();
        }
        catch (DatosNoDisponiblesException)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            ErrorConsulta = PanelEstado.Error("No se pudieron consultar los datos", "Vuelve a intentar cuando SQL Server esté disponible.");
            return null;
        }
    }
}
