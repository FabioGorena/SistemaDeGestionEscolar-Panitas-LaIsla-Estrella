using System.Security.Claims;
using Estrella.Application;
using Estrella.Application.Prestamos;
using Estrella.Web.Seguridad;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Estrella.Web.Pages.Estrella.Historial;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PersonalModel(IPrestamosPersonales prestamos) : PageModel
{
    public PanelEstado Detalle { get; private set; } =
        PanelEstado.Pendiente("CU04 mostrará las fechas, los ejemplares y las devoluciones de tus préstamos.");

    public async Task<IActionResult> OnGetAsync(int? idPrestamo, CancellationToken ct)
    {
        if (!ModelState.IsValid || idPrestamo is <= 0)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            Detalle = PanelEstado.Error("Préstamo no válido", "Usa un identificador de préstamo positivo.");
        }
        else if (idPrestamo is int id)
        {
            if (!int.TryParse(User.FindFirstValue(SesionCookie.IdPersona), out var idPersona))
                return Forbid();

            try
            {
                if (!await prestamos.PerteneceAsync(id, idPersona, ct))
                {
                    Response.StatusCode = StatusCodes.Status404NotFound;
                    Detalle = PanelEstado.Vacio("Préstamo no encontrado", "Regresa a tu historial de préstamos.");
                }
            }
            catch (DatosNoDisponiblesException)
            {
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                Detalle = PanelEstado.Error("No se pudo verificar el préstamo", "Vuelve a intentar cuando SQL Server esté disponible.");
            }
        }

        return Page();
    }
}
