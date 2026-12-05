using Estrella.Application.Consultas;
using Estrella.Application.Uso;
using Estrella.Web.ViewModels;

namespace Estrella.Web.Pages.Estrella.Uso;

public sealed class DetalleModel(ConsultaUso uso) : ConsultaPaginaModel
{
    public int IdRecurso { get; private set; }
    public FiltroUso Filtro { get; private set; } = new();
    public DetalleUso? Resultado { get; private set; }
    public RangoCalendario Periodo { get; private set; }

    public async Task OnGetAsync(int idRecurso, FiltroUso filtro, CancellationToken ct)
    {
        IdRecurso = idRecurso;
        Filtro = filtro;
        Periodo = uso.Periodo(filtro);
        var errores = ConsultaUso.Validar(filtro);
        if (idRecurso <= 0)
            errores["idRecurso"] = ["Usa un identificador de recurso positivo."];
        if (!Validar(errores))
            return;

        Resultado = await ConsultarAsync(() => uso.DetalleAsync(idRecurso, filtro, ct));
        if (Resultado is null && ErrorConsulta is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            ErrorConsulta = PanelEstado.Vacio("Recurso no encontrado", "Vuelve al inventario para elegir otro recurso.");
        }
    }
}
