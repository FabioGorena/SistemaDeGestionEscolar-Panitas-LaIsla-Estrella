using Estrella.Application.Prestamos;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.ViewModels;

public abstract class HistorialPaginaModel(ConsultaHistorial consulta) : ConsultaPaginaModel
{
    public abstract bool Personal { get; }
    public FiltroHistorial Filtro { get; private set; } = new();
    public ListadoHistorial? Listado { get; private set; }
    public DetalleHistorial? Detalle { get; private set; }
    public PanelEstado? EstadoDetalle { get; private set; }
    public string Destino => Personal ? "/Estrella/Historial/Personal" : "/Estrella/Historial/General";
    public Dictionary<string, string> Rutas => SgeUi.Filtros(("q", Filtro.Q), ("rol", Filtro.Rol), ("estado", Filtro.Estado),
        ("idRecurso", Filtro.IdRecurso), ("desde", Filtro.Desde), ("hasta", Filtro.Hasta), ("tamanoPagina", Filtro.TamanoPagina));

    protected async Task<IActionResult> CargarAsync(FiltroHistorial filtro, int? idPrestamo, int? persona, CancellationToken ct)
    {
        Filtro = filtro;
        var errores = ConsultaHistorial.Validar(filtro, Personal);
        if (idPrestamo is <= 0)
            errores["idPrestamo"] = ["Usa un identificador de préstamo positivo."];

        if (!Validar(errores))
            return Page();

        Listado = await ConsultarAsync(() => consulta.ListarAsync(filtro, persona, ct));
        if (ErrorConsulta is null && idPrestamo is int id)
        {
            Detalle = await ConsultarAsync(() => consulta.DetalleAsync(id, persona, ct));
            if (Detalle is null && ErrorConsulta is null)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                EstadoDetalle = PanelEstado.Vacio("Préstamo no encontrado", "El préstamo no está disponible en este historial.");
            }
        }

        return Page();
    }
}
