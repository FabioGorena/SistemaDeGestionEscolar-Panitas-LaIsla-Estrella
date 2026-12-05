using Estrella.Application.Recursos;
using Estrella.Web.ViewModels;

namespace Estrella.Web.Pages.Estrella.Uso;

public sealed class DetalleModel(ConsultaRecursos consulta) : DetalleRecursoModel(consulta)
{
    public Task OnGetAsync(int idRecurso, CancellationToken ct) => ConsultarAsync(idRecurso, false, ct);
}
