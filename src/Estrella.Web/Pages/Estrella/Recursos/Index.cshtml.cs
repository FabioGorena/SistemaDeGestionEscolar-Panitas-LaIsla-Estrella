using Estrella.Application.Recursos;
using Estrella.Web.ViewModels;

namespace Estrella.Web.Pages.Estrella.Recursos;

public sealed class IndexModel(ConsultaRecursos consulta) : ListadoRecursosModel(consulta)
{
    public override bool EsCatalogo => false;

    public Task OnGetAsync(FiltroRecursos filtro, CancellationToken ct) => ConsultarAsync(filtro, ct);
}
