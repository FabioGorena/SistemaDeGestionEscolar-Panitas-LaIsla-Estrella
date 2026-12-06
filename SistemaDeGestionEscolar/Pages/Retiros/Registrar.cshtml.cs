using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Pages.Retiros;

/// <summary>RegistrarRetiroView (Stitch INS-CU08-P26) — CU08 pasos 3 a 14.</summary>
public class RegistrarModel : PageModel
{
    public static readonly string[] MotivosPrincipales =
    [
        "Traslado a otra unidad educativa",
        "Cambio de domicilio de la familia",
        "Motivos de salud",
        "Motivos económicos",
        "Decisión familiar",
        "Otro motivo",
    ];

    private readonly RetirosController _controlador;

    public RegistrarModel(RetirosController controlador) => _controlador = controlador;

    [BindProperty(SupportsGet = true)] public string? Buscar { get; set; }
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }

    [BindProperty] public SolicitudRetiro Solicitud { get; set; } = new();
    [BindProperty] public bool Confirmado { get; set; }

    public IReadOnlyList<Inscripcion> Resultados { get; private set; } = [];
    public Inscripcion? Inscripcion { get; private set; }
    public string? MotivoNoPermitido { get; private set; }
    public ResumenEstudiante? Resumen { get; private set; }
    public bool PedirConfirmacion { get; private set; }
    public DateTime Hoy => _controlador.Hoy;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (Id is int id)
        {
            if (!await CargarAsync(id, ct))
            {
                TempData["Error"] = "No existe un estudiante con los datos proporcionados.";
                return RedirectToPage("Registrar");
            }
            Solicitud = new SolicitudRetiro { IdInscripcion = id, Fecha = Hoy, Tipo = TipoRetiro.Retiro };
        }
        else if (!string.IsNullOrWhiteSpace(Buscar))
        {
            Resultados = await _controlador.BuscarEstudianteAsync(null, Buscar, ct);
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await CargarAsync(Solicitud.IdInscripcion, ct))
        {
            TempData["Error"] = "No existe un estudiante con los datos proporcionados.";
            return RedirectToPage("Registrar");
        }
        if (MotivoNoPermitido is not null) return Page();

        if (!string.IsNullOrWhiteSpace(Solicitud.MotivoPrincipal) && !MotivosPrincipales.Contains(Solicitud.MotivoPrincipal))
            ModelState.AddModelError("Solicitud.MotivoPrincipal", "Seleccione un motivo de la lista.");
        foreach (var (campo, mensaje) in _controlador.ValidarDatos(Solicitud, Inscripcion!))
            ModelState.AddModelError($"Solicitud.{campo}", mensaje);
        if (!ModelState.IsValid) return Page();

        // Paso 8: el sistema solicita la confirmación (sin JavaScript se muestra en la misma página).
        if (!Confirmado)
        {
            PedirConfirmacion = true;
            return Page();
        }

        var resultado = await _controlador.RegistrarRetiroAsync(Solicitud, ct);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            return Page();
        }

        TempData["Exito"] = resultado.Mensaje;
        return RedirectToPage("Detalle", new { id = resultado.IdGenerado });
    }

    private async Task<bool> CargarAsync(int idInscripcion, CancellationToken ct)
    {
        Inscripcion = await _controlador.ObtenerInscripcionAsync(idInscripcion, ct);
        if (Inscripcion is null) return false;
        Id = idInscripcion;
        MotivoNoPermitido = _controlador.ValidarRetiro(Inscripcion);
        Resumen = await _controlador.ResumenAsync(Inscripcion, ct);
        ViewData["Gestion"] = $"Gestión {Inscripcion.Gestion.Anio}";
        return true;
    }
}
