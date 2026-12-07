using Estrella.Application.Recursos;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Controllers.Api;

[ApiController]
[Route("api/estrella")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RecursosController(ConsultaRecursos consulta, ControlRecurso control) : ControllerBase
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

    [HttpPost("recursos")]
    [Authorize(Policy = Politicas.Biblioteca)]
    public async Task<IActionResult> Registrar([FromBody] DatosRecurso entrada, CancellationToken ct)
    {
        var resultado = await control.RegistrarAsync(Operador, entrada, ct);
        if (!resultado.Correcto)
            return Responder(resultado);

        var ficha = await consulta.ObtenerAsync(resultado.Id!.Value, false, ct);
        return CreatedAtAction(nameof(Detalle), new { id = resultado.Id }, ficha);
    }

    [HttpPut("recursos/{id:int}")]
    [Authorize(Policy = Politicas.Biblioteca)]
    public async Task<IActionResult> Modificar(int id, [FromBody] DatosRecurso entrada, CancellationToken ct)
    {
        if (id <= 0)
            return IdInvalido();

        var resultado = await control.ModificarAsync(Operador, id, entrada, ct);
        return resultado.Correcto ? Ok(await consulta.ObtenerAsync(id, false, ct)) : Responder(resultado);
    }

    [HttpPatch("recursos/{id:int}/estado")]
    [Authorize(Policy = Politicas.Biblioteca)]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] CambioEstadoRecurso entrada, CancellationToken ct)
    {
        if (id <= 0)
            return IdInvalido();

        var resultado = await control.CambiarEstadoAsync(Operador, id, entrada, ct);
        return resultado.Correcto ? NoContent() : Responder(resultado);
    }

    [HttpGet("recursos/{id:int}/ejemplares")]
    [Authorize(Policy = Politicas.Administracion)]
    public async Task<IActionResult> Ejemplares(int id, [FromQuery] FiltroEjemplares filtro, CancellationToken ct)
    {
        if (id <= 0)
            return IdInvalido();
        var errores = ControlRecurso.Validar(filtro);
        if (errores.Count != 0)
            return ValidationProblem(new ValidationProblemDetails(errores));
        if (await consulta.DisponibilidadAsync(id, ct) is null)
            return NotFound();

        var resultado = await control.EjemplaresAsync(id, filtro, ct);
        return Ok(new { resultado.Items, Pagina = resultado.PaginaActual, resultado.TamanoPagina, resultado.Total });
    }

    [HttpPost("recursos/{id:int}/ejemplares")]
    [Authorize(Policy = Politicas.Biblioteca)]
    public async Task<IActionResult> AgregarEjemplares(int id, [FromBody] NuevosEjemplares entrada, CancellationToken ct)
    {
        if (id <= 0)
            return IdInvalido();

        var resultado = await control.AgregarEjemplaresAsync(Operador, id, entrada, ct);
        if (!resultado.Correcto)
            return Responder(resultado);

        return StatusCode(StatusCodes.Status201Created, new
        {
            resultado.Mensaje,
            Disponibilidad = await consulta.DisponibilidadAsync(id, ct)
        });
    }

    [HttpPatch("recursos/{id:int}/ejemplares/{idEjemplar:int}/estado")]
    [Authorize(Policy = Politicas.Biblioteca)]
    public async Task<IActionResult> CambiarEstadoEjemplar(int id, int idEjemplar, [FromBody] CambioEstadoRecurso entrada,
        CancellationToken ct)
    {
        if (id <= 0 || idEjemplar <= 0)
            return IdInvalido();

        var resultado = await control.CambiarEstadoEjemplarAsync(Operador, id, idEjemplar, entrada, ct);
        return resultado.Correcto ? NoContent() : Responder(resultado);
    }

    private OperadorRecursos Operador => SesionCookie.OperadorRecursosDe(User);

    private IActionResult IdInvalido() =>
        ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["id"] = ["Usa un identificador positivo."] }));

    private IActionResult Responder(ResultadoRecurso resultado) => resultado.Estado switch
    {
        EstadoOperacion.Invalido => ValidationProblem(new ValidationProblemDetails(
            resultado.Errores!.ToDictionary(e => e.Key, e => e.Value))),
        EstadoOperacion.NoEncontrado => Problem(statusCode: StatusCodes.Status404NotFound, title: resultado.Mensaje),
        EstadoOperacion.SinPermiso => Problem(statusCode: StatusCodes.Status403Forbidden, title: resultado.Mensaje),
        _ => Problem(statusCode: StatusCodes.Status409Conflict, title: resultado.Mensaje)
    };

    private async Task<IActionResult> ListarAsync(FiltroRecursos filtro, bool catalogo, CancellationToken ct)
    {
        var errores = ConsultaRecursos.Validar(filtro, catalogo);
        if (errores.Count != 0)
            return ValidationProblem(new ValidationProblemDetails(errores));

        var resultado = await consulta.ListarAsync(filtro, catalogo, ct);
        return Ok(new { resultado.Items, Pagina = resultado.PaginaActual, resultado.TamanoPagina, resultado.Total });
    }
}
