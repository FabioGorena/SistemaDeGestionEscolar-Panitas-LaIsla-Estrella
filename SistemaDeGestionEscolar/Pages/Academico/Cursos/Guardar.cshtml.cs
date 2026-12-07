using System.ComponentModel.DataAnnotations;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using Microsoft.AspNetCore.Mvc;

namespace SistemaDeGestionEscolar.Pages.Academico.Cursos;

public sealed class GuardarModel(CatalogoAcademicoService service) : CatalogoPageModel
{
    [BindProperty(SupportsGet = true)] public string Tipo { get; set; } = "paralelo";
    public CursoEntrada Curso { get; set; } = new();
    public ParaleloEntrada Paralelo { get; set; } = new();
    public IReadOnlyList<Curso> Cursos { get; private set; } = [];
    public IReadOnlyList<Turno> Turnos { get; private set; } = [];
    public IReadOnlyList<Paralelo> Paralelos { get; private set; } = [];
    public async Task<IActionResult> OnGetAsync(int? idCurso, CancellationToken ct)
    {
        if (Tipo is not ("curso" or "paralelo")) return NotFound();
        await Cargar(ct);
        if (idCurso.HasValue && !Cursos.Any(c => c.IdCurso == idCurso)) return NotFound();
        Paralelo.IdCurso = idCurso ?? 0;
        return Page();
    }
    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (Tipo is not ("curso" or "paralelo")) return BadRequest();
        if (Tipo == "curso") await TryUpdateModelAsync(Curso, nameof(Curso));
        else await TryUpdateModelAsync(Paralelo, nameof(Paralelo));
        await Cargar(ct);
        if (!ModelState.IsValid) return Page();
        try
        {
            if (Tipo == "curso")
            {
                var curso = await service.CrearCursoAsync(new(Curso.Nivel, Curso.Grado, Curso.Nombre), ct);
                Mensaje = "El curso se registró. Ahora puede configurar sus paralelos.";
                return RedirectToPage(new { Tipo = "paralelo", idCurso = curso.IdCurso });
            }
            await service.CrearParaleloAsync(new(Paralelo.IdCurso, Paralelo.IdTurno, Paralelo.Letra, Paralelo.CupoMaximo), ct);
            Mensaje = "El paralelo se registró correctamente.";
            return RedirectToPage("Index");
        }
        catch (ErrorAcademico error) { if (!RegistrarError(error)) return NotFound(); return Page(); }
    }
    private async Task Cargar(CancellationToken ct)
    {
        Cursos = (await service.ListarCursosAsync(ct)).Where(c => c.Activo).ToArray();
        Turnos = await service.ListarTurnosAsync(ct);
        Paralelos = await service.ListarParalelosAsync(ct: ct);
    }
}
public sealed class CursoEntrada
{
    [Required(ErrorMessage = "Seleccione el nivel.")] public string Nivel { get; set; } = "";
    [Range(1, 6, ErrorMessage = "El grado debe estar entre 1 y 6.")] public int Grado { get; set; } = 1;
    [Required(ErrorMessage = "Ingrese el nombre del curso."), StringLength(60, ErrorMessage = "El nombre admite hasta 60 caracteres.")] public string Nombre { get; set; } = "";
}
public sealed class ParaleloEntrada
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el curso.")] public int IdCurso { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el turno.")] public int IdTurno { get; set; }
    [Required(ErrorMessage = "Ingrese la letra del paralelo."), RegularExpression("^[a-zA-Z]$", ErrorMessage = "Use una letra de A a Z.")] public string Letra { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "La capacidad debe ser mayor que cero.")] public int CupoMaximo { get; set; } = 30;
}
