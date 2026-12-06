using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Pages.Retiros;

/// <summary>IndexRetirosView (Stitch INS-CU08-P27) — historial de retiros y punto de entrada de CU08.</summary>
public class IndexModel : PageModel
{
    public const int TamanoPagina = 10;
    public static readonly string[] Niveles = ["Inicial", "Primaria", "Secundaria"];

    private readonly RetirosController _controlador;

    public IndexModel(RetirosController controlador) => _controlador = controlador;

    [BindProperty(SupportsGet = true)] public string? Buscar { get; set; }
    [BindProperty(SupportsGet = true)] public int? Gestion { get; set; }
    [BindProperty(SupportsGet = true)] public string? Tipo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Nivel { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int Pagina { get; set; } = 1;

    public IReadOnlyList<GestionAcademica> Gestiones { get; private set; } = [];
    public GestionAcademica? GestionSeleccionada { get; private set; }
    public IReadOnlyList<Retiro> RetirosGestion { get; private set; } = [];
    public IReadOnlyList<Retiro> Retiros { get; private set; } = [];
    public IReadOnlyList<Retiro> PaginaActual { get; private set; } = [];
    public int TotalPaginas { get; private set; } = 1;

    public async Task OnGetAsync(CancellationToken ct)
    {
        if (Tipo is not null && !Enum.TryParse<TipoRetiro>(Tipo, out _)) Tipo = null;
        if (Nivel is not null && !Niveles.Contains(Nivel)) Nivel = null;

        Gestiones = await _controlador.ListarGestionesAsync(ct);
        // Por defecto, la gestión en curso
        Gestion ??= Gestiones.FirstOrDefault(g => g.Estado == nameof(EstadoGestion.EnCurso))?.IdGestion
                    ?? Gestiones.FirstOrDefault()?.IdGestion;
        GestionSeleccionada = Gestiones.FirstOrDefault(g => g.IdGestion == Gestion);
        if (GestionSeleccionada is not null) ViewData["Gestion"] = $"Gestión {GestionSeleccionada.Anio}";

        RetirosGestion = await _controlador.ListarRetirosAsync(Gestion, null, null, null, ct);
        Retiros = await _controlador.ListarRetirosAsync(Gestion, Buscar, Tipo, Nivel, ct);
        TotalPaginas = Math.Max(1, (int)Math.Ceiling(Retiros.Count / (double)TamanoPagina));
        Pagina = Math.Clamp(Pagina, 1, TotalPaginas);
        PaginaActual = Retiros.Skip((Pagina - 1) * TamanoPagina).Take(TamanoPagina).ToList();
    }

    public Dictionary<string, string> Ruta(int pagina)
    {
        var ruta = new Dictionary<string, string> { ["p"] = pagina.ToString() };
        if (!string.IsNullOrWhiteSpace(Buscar)) ruta["Buscar"] = Buscar;
        if (Gestion is not null) ruta["Gestion"] = Gestion.Value.ToString();
        if (Tipo is not null) ruta["Tipo"] = Tipo;
        if (Nivel is not null) ruta["Nivel"] = Nivel;
        return ruta;
    }
}
