using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SistemaDeGestionEscolar.Pages.Academico;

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
