using Estrella.Application;
using Estrella.Application.Recursos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Estrella.Web.ViewModels;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class ListadoRecursosModel(ConsultaRecursos consulta) : PageModel
{
    public FiltroRecursos Filtro { get; private set; } = new();
    public Pagina<RecursoListado>? Resultado { get; private set; }
    public PanelEstado? EstadoConsulta { get; private set; }
    public abstract bool EsCatalogo { get; }
    public string PaginaLista => EsCatalogo ? "/Estrella/Catalogo/Index" : "/Estrella/Recursos/Index";

    protected async Task ConsultarAsync(FiltroRecursos filtro, CancellationToken ct)
    {
        Filtro = filtro;
        foreach (var (campo, errores) in ConsultaRecursos.Validar(filtro, EsCatalogo))
        {
            foreach (var error in errores)
                ModelState.AddModelError(campo, error);
        }

        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        try
        {
            Resultado = await consulta.ListarAsync(filtro, EsCatalogo, ct);
            if (Resultado.Items.Count == 0)
            {
                var hayFiltros = !string.IsNullOrWhiteSpace(filtro.Q) || !string.IsNullOrEmpty(filtro.Tipo)
                    || !string.IsNullOrEmpty(filtro.Disponibilidad) || !string.IsNullOrEmpty(filtro.Estado);
                EstadoConsulta = (Resultado.Total, hayFiltros) switch
                {
                    (0, true) => PanelEstado.Vacio("No se encontraron recursos", "Prueba con otros términos o limpia los filtros."),
                    (0, false) => PanelEstado.Vacio("Todavía no hay recursos", "Aquí aparecerán los recursos cuando se registren."),
                    _ => PanelEstado.Vacio("Esta página no tiene resultados", "Usa la paginación para volver a los registros encontrados.")
                };
            }
        }
        catch (DatosNoDisponiblesException)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            EstadoConsulta = PanelEstado.Error("No se pudieron consultar los recursos", "Vuelve a intentar cuando SQL Server esté disponible.");
        }
    }
}
