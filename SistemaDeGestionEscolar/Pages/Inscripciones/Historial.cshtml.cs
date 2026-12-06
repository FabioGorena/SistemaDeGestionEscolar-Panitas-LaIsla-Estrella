using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Modulos.Inscripciones;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using Modelos = SistemaDeGestionEscolar.Modulos.Inscripciones.Models;

namespace SistemaDeGestionEscolar.Pages.Inscripciones;

/// <summary>CU06 - Historial de modificaciones de una inscripción (quién, cuándo y qué cambió).</summary>
public class HistorialModel(IConfiguration configuracion) : PageModel
{
    private readonly ControladorModificarInscripcion controlador = new ModuloInscripciones(configuracion).Modificacion;

    public Modelos.InscripcionActual Inscripcion { get; private set; } = null!;
    public List<Modelos.HistorialModificacion> Cambios { get; private set; } = [];
    public List<(int Id, string Numero, string Tipo, DateTime Fecha)> Constancias { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var inscripcion = await controlador.ObtenerInscripcionAsync(id, ct);
        if (inscripcion is null) return NotFound();
        Inscripcion = inscripcion;
        Cambios = await controlador.HistorialAsync(id, ct);
        Constancias = await controlador.ConstanciasAsync(id, ct);
        return Page();
    }
}
