using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Data;
using Microsoft.AspNetCore.Mvc;

namespace SistemaDeGestionEscolar.Pages.Academico.Cursos;

public sealed class IndexModel(CatalogoAcademicoService service, ConsultaOcupacion consulta) : CatalogoPageModel
{
    [BindProperty(SupportsGet = true)] public string? Buscar { get; set; }
    [BindProperty(SupportsGet = true)] public string? Nivel { get; set; }
    [BindProperty(SupportsGet = true)] public int? Turno { get; set; }
    [BindProperty(SupportsGet = true)] public int? Gestion { get; set; }
    [BindProperty(SupportsGet = true)] public string? Estado { get; set; }
    public IReadOnlyList<Curso> Cursos { get; private set; } = [];
    public IReadOnlyList<Paralelo> Paralelos { get; private set; } = [];
    public IReadOnlyList<Turno> Turnos { get; private set; } = [];
    public IReadOnlyList<GestionConsulta> Gestiones { get; private set; } = [];
    public IReadOnlyDictionary<int, int> Ocupacion { get; private set; } = new Dictionary<int, int>();
    public int Inscritos(int id) => Ocupacion.GetValueOrDefault(id);
    public bool Coincide(Paralelo p) => (!Turno.HasValue || p.IdTurno == Turno) && (Estado switch
    {
        "Inactivo" => !p.Activo,
        "Completo" => p.Activo && Inscritos(p.IdParalelo) >= p.CupoMaximo,
        "Proximo" => p.Activo && Inscritos(p.IdParalelo) < p.CupoMaximo && (long)Inscritos(p.IdParalelo) * 100 >= (long)p.CupoMaximo * 80,
        "Disponible" => p.Activo && Inscritos(p.IdParalelo) < p.CupoMaximo,
        _ => true
    });
    public async Task OnGetAsync(CancellationToken ct) => await Cargar(ct);
    public async Task<IActionResult> OnPostBajaAsync(int id, CancellationToken ct)
    {
        try { await service.DarDeBajaParaleloAsync(id, ct); Mensaje = "El paralelo se dio de baja. Se conserva su historial."; }
        catch (ErrorAcademico error) { if (!RegistrarError(error)) return NotFound(); await Cargar(ct); return Page(); }
        return RedirectToPage(new { Buscar, Nivel, Turno, Gestion, Estado });
    }
    private async Task Cargar(CancellationToken ct)
    {
        Gestiones = await consulta.GestionesAsync(ct);
        if (!Gestiones.Any(g => g.IdGestion == Gestion)) Gestion = Gestiones.FirstOrDefault()?.IdGestion;
        Ocupacion = Gestion.HasValue ? (await consulta.ParalelosAsync(Gestion.Value, ct)).ToDictionary(p => p.IdParalelo, p => p.Inscritos) : new Dictionary<int, int>();
        Turnos = await service.ListarTurnosAsync(ct);
        Paralelos = await service.ListarParalelosAsync(ct: ct);
        Cursos = (await service.ListarCursosAsync(ct)).Where(c =>
            (string.IsNullOrWhiteSpace(Buscar) || c.Nombre.Contains(Buscar.Trim(), StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrEmpty(Nivel) || c.Nivel == Nivel)
            && ((!Turno.HasValue && string.IsNullOrEmpty(Estado)) || Paralelos.Any(p => p.IdCurso == c.IdCurso && Coincide(p)))).ToArray();
    }
}
