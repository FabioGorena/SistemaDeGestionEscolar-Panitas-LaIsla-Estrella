using Estrella.Application.Acceso;
using Estrella.Application.Recursos;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Pages.Estrella.Recursos;

public sealed class FormularioModel(ConsultaRecursos consulta) : DetalleRecursoModel(consulta)
{
    public bool EsAlta { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken ct)
    {
        EsAlta = id is null;
        if (EsAlta)
            return User.IsInRole(RolesEstrella.Bibliotecario) ? Page() : Forbid();

        await ConsultarAsync(id!.Value, false, ct);
        return Page();
    }
}
