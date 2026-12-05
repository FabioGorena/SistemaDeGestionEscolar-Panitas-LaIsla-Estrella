using Estrella.Application.Recursos;
using Estrella.Web.ViewModels;

namespace Estrella.Web.Pages.Estrella.Solicitudes;

public sealed class NuevaModel(ConsultaRecursos consulta) : DetalleRecursoModel(consulta)
{
    public Task OnGetAsync(int idRecurso, CancellationToken ct) => ConsultarAsync(idRecurso, true, ct);
}
