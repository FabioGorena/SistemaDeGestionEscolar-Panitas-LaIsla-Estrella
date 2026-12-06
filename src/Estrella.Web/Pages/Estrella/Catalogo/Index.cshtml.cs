using Estrella.Application.Recursos;
using Estrella.Web.ViewModels;

namespace Estrella.Web.Pages.Estrella.Catalogo;

public sealed class IndexModel(ConsultaRecursos consulta) : ListadoRecursosModel(consulta)
{
    public override bool EsCatalogo => true;
    public bool VerSolicitudes { get; private set; }

    public async Task<Microsoft.AspNetCore.Mvc.IActionResult> OnGetAsync(FiltroRecursos filtro, string? vista, CancellationToken ct)
    {
        VerSolicitudes = vista == "solicitudes";
        if (VerSolicitudes) return RedirectToPage("/Estrella/Solicitudes/Index");
        await ConsultarAsync(filtro, ct);
        return Page();
    }
}
