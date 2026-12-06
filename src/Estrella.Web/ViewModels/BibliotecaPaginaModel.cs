using System.Security.Claims;
using Estrella.Application.Biblioteca;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.ViewModels;

public abstract class BibliotecaPaginaModel : ConsultaPaginaModel
{
    public bool PuedeOperar => Operador.PuedeOperar;
    protected OperadorBiblioteca Operador => new(SesionCookie.PersonaDe(User), User.FindFirstValue(ClaimTypes.Role));

    [TempData]
    public string? Confirmacion { get; set; }

    protected async Task<bool> GuardarAsync(Func<Task<ResultadoBiblioteca>> ejecutar, string mensaje)
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return false;
        }
        var resultado = await ConsultarAsync(ejecutar);
        if (resultado is null)
            return false;
        if (resultado.Error is { } error)
        {
            ModelState.AddModelError(string.Empty, error);
            Response.StatusCode = StatusCodes.Status409Conflict;
            return false;
        }

        Confirmacion = mensaje;
        if (resultado.Restricciones is { Count: > 0 } ids)
            Confirmacion += ids.Count == 1 ? $" Se aplicó la restricción #{ids[0]}."
                : $" Se aplicaron {ids.Count} restricciones ({string.Join(", ", ids.Select(id => $"#{id}"))}).";
        if (resultado.AvisoPendiente)
            Confirmacion += " Quedaron avisos pendientes de publicación. Puedes generarlos desde Control de alertas.";
        return true;
    }

    public static string Etiqueta(string? valor) => valor switch
    {
        "Dano" => "Daño",
        "Danado" => "Dañado",
        "Perdida" => "Pérdida",
        "DevueltoParcial" => "Devuelto parcial",
        "SuspensionPrestamo" => "Suspensión de préstamo",
        "ReposicionObligatoria" => "Reposición obligatoria",
        "LimiteCantidad" => "Límite de cantidad",
        _ => valor ?? "Pendiente"
    };
}
