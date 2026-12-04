using EscuelaPanitas.Academico;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EscuelaPanitas.Web.Pages.Academico;

public abstract class CatalogoPageModel : PageModel
{
    [TempData] public string? Mensaje { get; set; }
    protected bool RegistrarError(ErrorAcademico error)
    {
        if (error.Tipo == TipoErrorAcademico.NoEncontrado) return false;
        ModelState.AddModelError(string.Empty, error.Message);
        return true;
    }
}
