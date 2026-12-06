using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Modulos.Inscripciones;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Data;
using Modelos = SistemaDeGestionEscolar.Modulos.Inscripciones.Models;

namespace SistemaDeGestionEscolar.Pages.Inscripciones;

/// <summary>VistaConstanciaInscripcion (CU05) y constancia de modificación (CU06).</summary>
public class ConstanciaModel(IConfiguration configuracion) : PageModel
{
    private readonly InscripcionesRepositorio repositorio = new ModuloInscripciones(configuracion).Repositorio;

    public Modelos.Constancia Constancia { get; private set; } = null!;

    /// <summary>true cuando se llega aquí justo después de registrar o modificar.</summary>
    [BindProperty(SupportsGet = true)] public bool Nueva { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var constancia = await repositorio.ObtenerConstanciaAsync(id, ct);
        if (constancia is null) return NotFound();
        Constancia = constancia;
        return Page();
    }
}
