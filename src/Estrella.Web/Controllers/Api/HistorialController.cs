using System.ComponentModel.DataAnnotations;
using Estrella.Application.Acceso;
using Estrella.Application.Prestamos;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Controllers.Api;

[ApiController]
[Route("api/estrella/historial/prestamos")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HistorialController(ConsultaHistorial consulta) : ControllerBase
{
    [HttpGet("mio")]
    [Authorize(Policy = Politicas.Portal)]
    public async Task<IActionResult> Mio([FromQuery] FiltroHistorial filtro, CancellationToken ct) =>
        SesionCookie.PersonaDe(User) is int idPersona ? await ListarAsync(filtro, idPersona, ct) : Forbid();

    [HttpGet]
    [Authorize(Policy = Politicas.Administracion)]
    public Task<IActionResult> General([FromQuery] FiltroHistorial filtro, CancellationToken ct) =>
        ListarAsync(filtro, null, ct);

    [HttpGet("{id:int}")]
    [Authorize(Roles = RolesEstrella.Estudiante + "," + RolesEstrella.Director + "," + RolesEstrella.Bibliotecario)]
    public async Task<ActionResult<DetalleHistorial>> Detalle([Range(1, int.MaxValue)] int id, CancellationToken ct)
    {
        var estudiante = User.IsInRole(RolesEstrella.Estudiante);
        var idPersona = estudiante ? SesionCookie.PersonaDe(User) : null;
        if (estudiante && idPersona is null)
            return Forbid();

        var detalle = await consulta.DetalleAsync(id, idPersona, ct);
        return detalle is null ? NotFound() : Ok(detalle);
    }

    private async Task<IActionResult> ListarAsync(FiltroHistorial filtro, int? idPersona, CancellationToken ct)
    {
        var errores = ConsultaHistorial.Validar(filtro, idPersona.HasValue);
        if (errores.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errores));

        var resultado = await consulta.ListarAsync(filtro, idPersona, ct);
        return Ok(new
        {
            resultado.Filas.Items, Pagina = resultado.Filas.PaginaActual, resultado.Filas.TamanoPagina,
            resultado.Filas.Total, resultado.Indicadores
        });
    }
}
