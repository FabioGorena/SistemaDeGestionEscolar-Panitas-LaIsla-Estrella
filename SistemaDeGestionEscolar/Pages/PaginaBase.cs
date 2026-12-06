using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages;

/// <summary>
/// Base de las páginas de casos de uso: mensajes de éxito (entre redirecciones) y de error de negocio.
/// Los PageModel quedan delgados: la lógica vive en los servicios.
/// </summary>
public abstract class PaginaBase : PageModel
{
    [TempData] public string? MensajeExito { get; set; }

    public string? MensajeError { get; set; }

    /// <summary>Ejecuta la acción; si falla una regla de negocio deja el mensaje en <see cref="MensajeError"/>.</summary>
    protected async Task<bool> IntentarAsync(Func<Task> accion)
    {
        try
        {
            await accion();
            return true;
        }
        catch (ErrorNegocio ex)
        {
            MensajeError = ex.Message;
            return false;
        }
    }

    protected void GuardarTemporal<T>(string clave, T valor) =>
        TempData[clave] = System.Text.Json.JsonSerializer.Serialize(valor);

    protected T? TomarTemporal<T>(string clave) =>
        TempData[clave] is string json ? System.Text.Json.JsonSerializer.Deserialize<T>(json) : default;
}
