using Estrella.Application.Consultas;
using Estrella.Application.Uso;
using Estrella.Web.ViewModels;

namespace Estrella.Web.Pages.Estrella.Uso;

public sealed class IndexModel(ConsultaUso uso) : ConsultaPaginaModel
{
    public FiltroUso Filtro { get; private set; } = new();
    public ResumenUso? Resumen { get; private set; }
    public RangoCalendario Periodo { get; private set; }

    public async Task OnGetAsync(FiltroUso filtro, CancellationToken ct)
    {
        Filtro = filtro;
        Periodo = uso.Periodo(filtro);
        if (Validar(ConsultaUso.Validar(filtro)))
            Resumen = await ConsultarAsync(() => uso.ResumenAsync(filtro, ct));
    }
}
