using System.ComponentModel.DataAnnotations;
using Estrella.Application.Alertas;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Controllers.Api;

[ApiController]
[Route("api/estrella/alertas")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AlertasController(ControlAlertas alertas) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Politicas.Administracion)]
    public async Task<IActionResult> Consultar([FromQuery] FiltroAlertas filtro, CancellationToken ct)
    {
        var errores = ControlAlertas.Validar(filtro);
        if (errores.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errores));

        var resultado = await alertas.AdministrativasAsync(filtro, ct);
        return Ok(new
        {
            resultado.Alertas.Items, Pagina = resultado.Alertas.PaginaActual, resultado.Alertas.TamanoPagina,
            resultado.Alertas.Total, resultado.Indicadores
        });
    }

    [HttpPost("{id:int}/reenviar")]
    [Authorize(Policy = Politicas.Biblioteca)]
    public async Task<IActionResult> Reenviar([Range(1, int.MaxValue)] int id, CancellationToken ct)
    {
        var resultado = await alertas.ReenviarAsync(id, ct);
        return resultado.Resultado switch
        {
            ResultadoAlerta.Correcto => Ok(resultado.Envio),
            ResultadoAlerta.NoEncontrada => NotFound(),
            ResultadoAlerta.SinProveedor => Problem(statusCode: 409, title: "Canal sin proveedor configurado."),
            _ => Problem(statusCode: 409, title: "La alerta ya no admite reenvío.")
        };
    }
}
