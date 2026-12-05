using Estrella.Application.Alertas;
using Estrella.Web.Seguridad;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Estrella.Web.Pages.Estrella;

public sealed class AlertasModel(ControlAlertas alertas, IAuthorizationService autorizacion) : ConsultaPaginaModel
{
    public FiltroAlertas Filtro { get; private set; } = new();
    public ListadoAlertas? Resultado { get; private set; }
    public PanelEstado? EstadoOperacion { get; private set; }
    public int DiasPreaviso => alertas.DiasPreaviso;
    public Dictionary<string, string> Rutas => SgeUi.Filtros(("estado", Filtro.Estado), ("canal", Filtro.Canal),
        ("tipo", Filtro.Tipo), ("desde", Filtro.Desde), ("hasta", Filtro.Hasta), ("tamanoPagina", Filtro.TamanoPagina));

    [TempData]
    public string? Confirmacion { get; set; }

    public Task OnGetAsync(FiltroAlertas filtro, CancellationToken ct) => CargarAsync(filtro, ct);

    public Task<IActionResult> OnPostReenviarAsync(int id, [FromQuery] FiltroAlertas filtro, CancellationToken ct) =>
        OperarAsync(filtro, id > 0, async () =>
        {
            var resultado = await alertas.ReenviarAsync(id, ct);
            return (resultado.Resultado, "Se publicó el aviso en el centro de notificaciones.");
        }, ct);

    public Task<IActionResult> OnPostGenerarPrestamosAsync(int? idPrestamo, [FromQuery] FiltroAlertas filtro, CancellationToken ct) =>
        OperarAsync(filtro, idPrestamo is null or > 0, async () =>
            MensajeGeneracion(await alertas.GenerarPrestamosAsync(idPrestamo, ct)), ct);

    public Task<IActionResult> OnPostGenerarRestriccionAsync(int idRestriccion, [FromQuery] FiltroAlertas filtro, CancellationToken ct) =>
        OperarAsync(filtro, idRestriccion > 0, async () =>
            MensajeGeneracion(await alertas.GenerarRestriccionAsync(idRestriccion, ct)), ct);

    private async Task CargarAsync(FiltroAlertas filtro, CancellationToken ct)
    {
        Filtro = filtro;
        if (Validar(ControlAlertas.Validar(filtro)))
            Resultado = await ConsultarAsync(() => alertas.AdministrativasAsync(filtro, ct));
    }

    private async Task<IActionResult> OperarAsync(FiltroAlertas filtro, bool idValido,
        Func<Task<(ResultadoAlerta Estado, string Mensaje)>> ejecutar, CancellationToken ct)
    {
        if (!(await autorizacion.AuthorizeAsync(User, Politicas.Biblioteca)).Succeeded)
            return Forbid();

        Filtro = filtro;
        if (!idValido)
            ModelState.AddModelError("id", "Usa un identificador positivo.");
        if (!Validar(ControlAlertas.Validar(filtro)))
            return Page();

        var respuesta = await ConsultarAsync(async () =>
        {
            var (estado, mensaje) = await ejecutar();
            return new RespuestaOperacion(estado, mensaje);
        });
        if (respuesta is null)
            return Page();
        if (respuesta.Estado == ResultadoAlerta.Correcto)
        {
            Confirmacion = respuesta.Mensaje;
            var ruta = new RouteValueDictionary();
            foreach (var (campo, valor) in Rutas)
                ruta.Add(campo, valor);
            return RedirectToPage(ruta);
        }

        var (codigo, detalle) = respuesta.Estado switch
        {
            ResultadoAlerta.NoEncontrada => (404, "No se encontró el registro indicado."),
            ResultadoAlerta.SinProveedor => (409, "El canal de la alerta aún no tiene proveedor configurado."),
            ResultadoAlerta.RestriccionNoVigente => (409, "La restricción debe estar vigente para generar un aviso."),
            _ => (409, "La operación está en conflicto. Actualiza el listado antes de intentar de nuevo.")
        };
        Response.StatusCode = codigo;
        EstadoOperacion = PanelEstado.Error("No se aplicó la operación", detalle);
        await CargarAsync(filtro, ct);
        return Page();
    }

    private static (ResultadoAlerta, string) MensajeGeneracion(GeneracionAlertas resultado) =>
        (resultado.Resultado, resultado.Generadas switch
        {
            0 => "No hay avisos nuevos para generar con ese criterio.",
            1 => "Se generó y publicó 1 aviso en Sistema.",
            _ => $"Se generaron y publicaron {resultado.Generadas} avisos en Sistema."
        });

    private sealed record RespuestaOperacion(ResultadoAlerta Estado, string Mensaje);
}
