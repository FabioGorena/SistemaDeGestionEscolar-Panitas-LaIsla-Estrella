using Estrella.Application.Alertas;
using Estrella.Web.Seguridad;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Pages.Estrella;

public sealed class NotificacionesModel(ControlAlertas alertas) : ConsultaPaginaModel
{
    public FiltroAvisos Filtro { get; private set; } = new();
    public AvisosPersonales? Resultado { get; private set; }
    public PanelEstado? EstadoOperacion { get; private set; }

    [TempData]
    public string? Confirmacion { get; set; }

    public async Task<IActionResult> OnGetAsync(FiltroAvisos filtro, CancellationToken ct)
    {
        if (SesionCookie.PersonaDe(User) is not int idPersona)
            return Forbid();

        return await CargarAsync(filtro, idPersona, ct);
    }

    public Task<IActionResult> OnPostMarcarLeidaAsync(int id, [FromQuery] FiltroAvisos filtro, CancellationToken ct) =>
        OperarAsync(filtro, async persona =>
        {
            if (id <= 0)
            {
                ModelState.AddModelError("id", "Usa un identificador de aviso positivo.");
                return null;
            }

            var resultado = await alertas.MarcarLeidaAsync(persona, id, ct);
            if (resultado == ResultadoAlerta.Correcto)
                return "Aviso marcado como leído.";

            EstadoOperacion = PanelEstado.Error("Aviso no disponible", "El aviso solicitado no está disponible en tu centro de notificaciones.");
            return null;
        }, ct);

    public Task<IActionResult> OnPostMarcarLeidasAsync([FromQuery] FiltroAvisos filtro, CancellationToken ct) =>
        OperarAsync(filtro, async persona =>
        {
            var cantidad = await alertas.MarcarLeidasAsync(persona, ct);
            return cantidad switch
            {
                0 => "Ya estás al día con tus avisos.",
                1 => "Se marcó 1 aviso como leído.",
                _ => $"Se marcaron {cantidad} avisos como leídos."
            };
        }, ct);

    private async Task<IActionResult> CargarAsync(FiltroAvisos filtro, int idPersona, CancellationToken ct)
    {
        Filtro = filtro;
        if (Validar(ControlAlertas.Validar(filtro)))
            Resultado = await ConsultarAsync(() => alertas.PersonalesAsync(idPersona, filtro, ct));

        return Page();
    }

    private async Task<IActionResult> OperarAsync(FiltroAvisos filtro, Func<int, Task<string?>> ejecutar, CancellationToken ct)
    {
        if (SesionCookie.PersonaDe(User) is not int idPersona)
            return Forbid();

        Filtro = filtro;
        if (!Validar(ControlAlertas.Validar(filtro)))
            return Page();

        var mensaje = await ConsultarAsync(() => ejecutar(idPersona));
        if (ErrorConsulta is not null)
            return Page();
        if (mensaje is null)
        {
            if (EstadoOperacion is not null)
                Response.StatusCode = StatusCodes.Status404NotFound;
            return await CargarAsync(filtro, idPersona, ct);
        }

        Confirmacion = mensaje;
        return RedirectToPage(new { noLeidas = filtro.NoLeidas, tamanoPagina = filtro.TamanoPagina });
    }
}
