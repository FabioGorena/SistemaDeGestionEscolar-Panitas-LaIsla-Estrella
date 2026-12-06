using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Pages.Inscripciones;

/// <summary>IndexInscripcionesView — CU07 pasos 1 a 3: listar, buscar y seleccionar la inscripción.</summary>
public class IndexModel : PageModel
{
    public const int TamanoPagina = 15;

    private readonly InscripcionesController _controlador;

    public IndexModel(InscripcionesController controlador) => _controlador = controlador;

    [BindProperty(SupportsGet = true)] public string? Buscar { get; set; }
    [BindProperty(SupportsGet = true)] public int? Gestion { get; set; }
    [BindProperty(SupportsGet = true)] public string? Estado { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int Pagina { get; set; } = 1;

    public IReadOnlyList<GestionAcademica> Gestiones { get; private set; } = [];
    public IReadOnlyList<Inscripcion> Inscripciones { get; private set; } = [];
    public IReadOnlyList<Inscripcion> PaginaActual { get; private set; } = [];
    public int TotalPaginas { get; private set; } = 1;
    public DateTime Hoy => _controlador.Hoy;

    public static readonly string[] Estados = ["Pendiente", "Activa", "Anulada", "Retirada"];

    public async Task OnGetAsync(CancellationToken ct)
    {
        if (Estado is not null && !Estados.Contains(Estado)) Estado = null;
        Gestiones = await _controlador.ListarGestionesAsync(ct);
        Inscripciones = await _controlador.ListarInscripcionesAsync(Gestion, Estado, Buscar, ct);
        TotalPaginas = Math.Max(1, (int)Math.Ceiling(Inscripciones.Count / (double)TamanoPagina));
        Pagina = Math.Clamp(Pagina, 1, TotalPaginas);
        PaginaActual = Inscripciones.Skip((Pagina - 1) * TamanoPagina).Take(TamanoPagina).ToList();
    }

    public string? MotivoNoAnulable(Inscripcion i) => _controlador.ValidarAnulacion(i);

    public static string ClaseEstado(string estado) => estado switch
    {
        "Activa" => "badge-success",
        "Pendiente" => "badge-warning",
        "Anulada" => "badge-error",
        _ => "",
    };

    public Dictionary<string, string> Ruta(int pagina)
    {
        var ruta = new Dictionary<string, string> { ["p"] = pagina.ToString() };
        if (!string.IsNullOrWhiteSpace(Buscar)) ruta["Buscar"] = Buscar;
        if (Gestion is not null) ruta["Gestion"] = Gestion.Value.ToString();
        if (Estado is not null) ruta["Estado"] = Estado;
        return ruta;
    }
}
