using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Pages.Inscripciones;

/// <summary>AnularInscripcionView (Stitch INS-CU07-P25) — CU07 pasos 4 a 11.</summary>
public class AnularModel : PageModel
{
    public const int LongitudMaximaDetalle = 240;

    public static readonly string[] Causales =
    [
        "Error de registro",
        "Inscripción duplicada",
        "Desistimiento del tutor antes de inicio de clases",
        "Datos del estudiante incorrectos",
        "Otro motivo administrativo",
    ];

    private readonly InscripcionesController _controlador;

    public AnularModel(InscripcionesController controlador) => _controlador = controlador;

    public Inscripcion Inscripcion { get; private set; } = null!;
    public string? MotivoNoAnulable { get; private set; }
    public int PrestamosPendientes { get; private set; }

    [BindProperty, Required(ErrorMessage = "Seleccione la causal de anulación.")]
    public string? Causal { get; set; }

    [BindProperty, Required(ErrorMessage = "Describa el detalle o la resolución administrativa.")]
    [StringLength(LongitudMaximaDetalle, ErrorMessage = "Máximo {1} caracteres.")]
    public string? Detalle { get; set; }

    [BindProperty]
    public bool Confirmo { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        if (!await CargarAsync(id, ct))
        {
            TempData["Error"] = "No existe una inscripción que coincida con los datos proporcionados.";
            return RedirectToPage("Index");
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken ct)
    {
        if (!await CargarAsync(id, ct))
        {
            TempData["Error"] = "No existe una inscripción que coincida con los datos proporcionados.";
            return RedirectToPage("Index");
        }
        if (MotivoNoAnulable is not null) return Page();

        if (Causal is not null && !Causales.Contains(Causal))
            ModelState.AddModelError(nameof(Causal), "Seleccione una causal de la lista.");
        if (!Confirmo)
            ModelState.AddModelError(nameof(Confirmo), "Debe confirmar la anulación marcando la casilla.");
        if (!ModelState.IsValid) return Page();

        var resultado = await _controlador.AnularInscripcionAsync(id, Causal!, Detalle, ct);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            return Page();
        }

        TempData["Exito"] = resultado.Mensaje;
        return RedirectToPage("Index", new { Buscar = Inscripcion.Codigo });
    }

    private async Task<bool> CargarAsync(int id, CancellationToken ct)
    {
        var inscripcion = await _controlador.BuscarInscripcionAsync(id, ct);
        if (inscripcion is null) return false;
        Inscripcion = inscripcion;
        MotivoNoAnulable = _controlador.ValidarAnulacion(inscripcion);
        PrestamosPendientes = await _controlador.ContarPrestamosPendientesAsync(inscripcion.Estudiante.IdEstudiante, ct);
        ViewData["Gestion"] = $"Gestión {inscripcion.Gestion.Anio}";
        return true;
    }
}
