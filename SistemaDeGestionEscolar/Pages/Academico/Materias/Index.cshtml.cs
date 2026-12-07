using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using Microsoft.AspNetCore.Mvc;

namespace SistemaDeGestionEscolar.Pages.Academico.Materias;

public sealed class IndexModel(CatalogoAcademicoService service) : CatalogoPageModel
{
    [BindProperty(SupportsGet = true)] public string? Buscar { get; set; }
    [BindProperty(SupportsGet = true)] public int? Area { get; set; }
    [BindProperty(SupportsGet = true)] public string? Estado { get; set; }
    public IReadOnlyList<Materia> Materias { get; private set; } = [];
    public IReadOnlyList<AreaAcademica> Areas { get; private set; } = [];
    public async Task OnGetAsync(CancellationToken ct) => await Cargar(ct);
    public async Task<IActionResult> OnPostDesactivarAsync(int id, CancellationToken ct)
    {
        try { await service.DesactivarMateriaAsync(id, ct); Mensaje = "La materia se desactivó. Se conserva su historial."; }
        catch (ErrorAcademico error) { if (!RegistrarError(error)) return NotFound(); await Cargar(ct); return Page(); }
        return RedirectToPage(new { Buscar, Area, Estado });
    }
    private async Task Cargar(CancellationToken ct)
    {
        Areas = await service.ListarAreasAsync(ct);
        Materias = (await service.ListarMateriasAsync(ct)).Where(m =>
            (string.IsNullOrWhiteSpace(Buscar) || m.Codigo.Contains(Buscar.Trim(), StringComparison.OrdinalIgnoreCase) || m.Nombre.Contains(Buscar.Trim(), StringComparison.OrdinalIgnoreCase))
            && (!Area.HasValue || m.IdAreaAcademica == Area)
            && (Estado != "Activa" || m.Activo) && (Estado != "Inactiva" || !m.Activo)).ToArray();
    }
}
