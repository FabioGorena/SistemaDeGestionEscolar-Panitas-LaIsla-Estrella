using System.ComponentModel.DataAnnotations;
using Estrella.Application.Uso;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Controllers.Api;

[ApiController]
[Authorize(Policy = Politicas.Administracion)]
[Route("api/estrella/uso")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class UsoController(ConsultaUso uso) : ControllerBase
{
    [HttpGet("resumen")]
    public async Task<IActionResult> Resumen([FromQuery] FiltroUso filtro, CancellationToken ct)
    {
        var errores = ConsultaUso.Validar(filtro);
        if (errores.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errores));

        var resultado = await uso.ResumenAsync(filtro, ct);
        return Ok(new
        {
            Desde = resultado.Periodo.Desde, Hasta = resultado.Periodo.Hasta, resultado.UmbralStock,
            resultado.Indicadores, resultado.MayorUso, resultado.MenorUso, resultado.PorTipo, resultado.PorRolActual,
            BajoStock = new { resultado.BajoStock.Items, Pagina = resultado.BajoStock.PaginaActual,
                resultado.BajoStock.TamanoPagina, resultado.BajoStock.Total }
        });
    }

    [HttpGet("recursos/{idRecurso:int}")]
    public async Task<IActionResult> Recurso([Range(1, int.MaxValue)] int idRecurso, [FromQuery] FiltroUso filtro, CancellationToken ct)
    {
        var errores = ConsultaUso.Validar(filtro);
        if (errores.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errores));

        var resultado = await uso.DetalleAsync(idRecurso, filtro, ct);
        if (resultado is null)
            return NotFound();

        var recientes = resultado.Actividad.Recientes;
        return Ok(new
        {
            resultado.Ficha, Desde = resultado.Periodo.Desde, Hasta = resultado.Periodo.Hasta,
            resultado.Actividad.Indicadores, resultado.Actividad.Meses,
            Recientes = new { recientes.Items, Pagina = recientes.PaginaActual, recientes.TamanoPagina, recientes.Total }
        });
    }
}
