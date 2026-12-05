using Estrella.Application.Recursos;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Controllers.Api;

[ApiController]
[Route("api/estrella")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RecursosController(ConsultaRecursos consulta) : ControllerBase
{
    [HttpGet("recursos")]
    [Authorize(Policy = Politicas.Administracion)]
    public Task<IActionResult> Listar([FromQuery] FiltroRecursos filtro, CancellationToken ct) =>
        ListarAsync(filtro, false, ct);

    [HttpGet("catalogo")]
    [Authorize(Policy = Politicas.Portal)]
    public Task<IActionResult> Catalogo([FromQuery] FiltroRecursos filtro, CancellationToken ct) =>
        ListarAsync(filtro, true, ct);

    [HttpGet("recursos/{id:int}")]
    [Authorize(Policy = Politicas.Administracion)]
    public async Task<ActionResult<RecursoDetalle>> Detalle(int id, CancellationToken ct)
    {
        if (id <= 0)
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["id"] = ["Usa un identificador positivo."] }));

        var recurso = await consulta.ObtenerAsync(id, false, ct);
        return recurso is null ? NotFound() : Ok(recurso);
    }

    [HttpGet("recursos/{id:int}/disponibilidad")]
    [Authorize(Policy = Politicas.Administracion)]
    public async Task<ActionResult<RecursoDisponibilidad>> Disponibilidad(int id, CancellationToken ct)
    {
        if (id <= 0)
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["id"] = ["Usa un identificador positivo."] }));

        var resultado = await consulta.DisponibilidadAsync(id, ct);
        return resultado is null ? NotFound() : Ok(resultado);
    }

    private async Task<IActionResult> ListarAsync(FiltroRecursos filtro, bool catalogo, CancellationToken ct)
    {
        var errores = ConsultaRecursos.Validar(filtro, catalogo);
        if (errores.Count != 0)
            return ValidationProblem(new ValidationProblemDetails(errores));

        var resultado = await consulta.ListarAsync(filtro, catalogo, ct);
        return Ok(new { resultado.Items, Pagina = resultado.PaginaActual, resultado.TamanoPagina, resultado.Total });
    }
}
