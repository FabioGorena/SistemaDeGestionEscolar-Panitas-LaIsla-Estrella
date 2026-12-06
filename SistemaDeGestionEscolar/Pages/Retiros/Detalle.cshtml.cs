using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Pages.Retiros;

/// <summary>Detalle de un retiro registrado y su constancia (CU08, paso 14 y "Ver detalle" de P27).</summary>
public class DetalleModel : PageModel
{
    private readonly RetirosController _controlador;

    public DetalleModel(RetirosController controlador) => _controlador = controlador;

    public Retiro Retiro { get; private set; } = null!;
    public IReadOnlyList<Nota> Notas { get; private set; } = [];
    public int ComportamientosRestantes { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var retiro = await _controlador.ObtenerRetiroAsync(id, ct);
        if (retiro is null)
        {
            TempData["Error"] = "El retiro solicitado no existe.";
            return RedirectToPage("Index");
        }
        Retiro = retiro;
        Notas = await _controlador.ConsultarNotasAsync(retiro.Inscripcion.Estudiante.IdEstudiante, ct);
        ComportamientosRestantes = (await _controlador.ConsultarComportamientoAsync(retiro.Inscripcion.Estudiante.IdEstudiante, ct)).Count;
        ViewData["Gestion"] = $"Gestión {retiro.Inscripcion.Gestion.Anio}";
        return Page();
    }
}
