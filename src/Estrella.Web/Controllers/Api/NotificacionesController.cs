using System.ComponentModel.DataAnnotations;
using Estrella.Application.Alertas;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Controllers.Api;

[ApiController]
[Authorize(Policy = Politicas.Portal)]
[Route("api/estrella/notificaciones")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificacionesController(ControlAlertas alertas) : ControllerBase
{
    [HttpGet("mias")]
    public async Task<IActionResult> Mias([FromQuery] FiltroAvisos filtro, CancellationToken ct)
    {
        if (SesionCookie.PersonaDe(User) is not int idPersona)
            return Forbid();

        var errores = ControlAlertas.Validar(filtro);
        if (errores.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errores));

        var resultado = await alertas.PersonalesAsync(idPersona, filtro, ct);
        return Ok(new
        {
            resultado.Avisos.Items, Pagina = resultado.Avisos.PaginaActual, resultado.Avisos.TamanoPagina,
            resultado.Avisos.Total, resultado.NoLeidas
        });
    }

    [HttpPatch("{id:int}/leida")]
    public async Task<IActionResult> Marcar([Range(1, int.MaxValue)] int id, CancellationToken ct)
    {
        if (SesionCookie.PersonaDe(User) is not int idPersona)
            return Forbid();

        var resultado = await alertas.MarcarLeidaAsync(idPersona, id, ct);
        return resultado == ResultadoAlerta.Correcto ? NoContent() : NotFound();
    }

    [HttpPost("mias/marcar-leidas")]
    public async Task<IActionResult> MarcarTodas(CancellationToken ct)
    {
        if (SesionCookie.PersonaDe(User) is not int idPersona)
            return Forbid();

        return Ok(new { CantidadMarcada = await alertas.MarcarLeidasAsync(idPersona, ct) });
    }
}
