using Estrella.Application;
using Estrella.Application.Recursos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Estrella.Web.ViewModels;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class DetalleRecursoModel(ConsultaRecursos consulta) : PageModel
{
    public RecursoDetalle? Detalle { get; private set; }
    public PanelEstado? EstadoConsulta { get; private set; }

    protected async Task ConsultarAsync(int idRecurso, bool catalogo, CancellationToken ct)
    {
        try
        {
            if (idRecurso > 0)
                Detalle = await consulta.ObtenerAsync(idRecurso, catalogo, ct);

            if (Detalle is null)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                EstadoConsulta = PanelEstado.Vacio("Recurso no encontrado", "El recurso no está disponible para esta consulta.");
            }
        }
        catch (DatosNoDisponiblesException)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            EstadoConsulta = PanelEstado.Error("No se pudo consultar el recurso", "Vuelve a intentar cuando SQL Server esté disponible.");
        }
    }
}
