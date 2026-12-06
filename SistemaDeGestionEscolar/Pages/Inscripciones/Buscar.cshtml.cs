using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Modulos.Inscripciones;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using Modelos = SistemaDeGestionEscolar.Modulos.Inscripciones.Models;

namespace SistemaDeGestionEscolar.Pages.Inscripciones;

/// <summary>CU06 - FormularioBuscarInscripcionView.</summary>
public class BuscarModel(IConfiguration configuracion) : PageModel
{
    private readonly ControladorModificarInscripcion controlador = new ModuloInscripciones(configuracion).Modificacion;

    /// <summary>txtCriterio: CI del estudiante o número de inscripción.</summary>
    [BindProperty(SupportsGet = true)] public string? Criterio { get; set; }

    public List<Modelos.InscripcionResumen> Resultados { get; private set; } = [];
    public bool Buscado { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (Criterio is null) return Page();
        Buscado = true;
        if (string.IsNullOrWhiteSpace(Criterio) || Criterio.Trim().Length > 20)
        {
            Error = "Ingrese el CI del estudiante o el número de inscripción.";
            return Page();
        }
        try
        {
            Resultados = await controlador.BuscarInscripcionAsync(Criterio, ct);
        }
        catch (SqlException)
        {
            Error = "No se pudo conectar con la base de datos. Revise ConnectionStrings:GestionEscolar.";
        }
        // Un único resultado modificable: ir directo al formulario de modificación.
        if (Resultados.Count == 1 && Resultados[0].EsModificable)
            return RedirectToPage("Modificar", new { id = Resultados[0].IdInscripcion });
        return Page();
    }
}
