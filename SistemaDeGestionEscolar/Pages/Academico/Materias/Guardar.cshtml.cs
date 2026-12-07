using System.ComponentModel.DataAnnotations;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using Microsoft.AspNetCore.Mvc;

namespace SistemaDeGestionEscolar.Pages.Academico.Materias;

public sealed class GuardarModel(CatalogoAcademicoService service) : CatalogoPageModel
{
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty(SupportsGet = true)] public bool Detalle { get; set; }
    [BindProperty] public MateriaEntrada Datos { get; set; } = new();
    public bool Activo { get; private set; } = true;
    public IReadOnlyList<AreaAcademica> Areas { get; private set; } = [];
    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (Detalle && !Id.HasValue) return NotFound();
        if (Id.HasValue)
        {
            try
            {
                var m = await service.ObtenerMateriaAsync(Id.Value, ct);
                Activo = m.Activo;
                Datos = new() { Codigo = m.Codigo, Nombre = m.Nombre, IdAreaAcademica = m.IdAreaAcademica, Descripcion = m.Descripcion, CargaHorariaSemanal = m.CargaHorariaSemanal };
            }
            catch (ErrorAcademico error) when (error.Tipo == TipoErrorAcademico.NoEncontrado || error.Tipo == TipoErrorAcademico.Validacion) { return NotFound(); }
        }
        Areas = await service.ListarAreasAsync(ct);
        return Page();
    }
    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (Detalle) return BadRequest();
        Areas = await service.ListarAreasAsync(ct);
        if (Id.HasValue)
        {
            try { Activo = (await service.ObtenerMateriaAsync(Id.Value, ct)).Activo; }
            catch (ErrorAcademico error) when (error.Tipo is TipoErrorAcademico.NoEncontrado or TipoErrorAcademico.Validacion) { return NotFound(); }
        }
        if (!ModelState.IsValid) return Page();
        try
        {
            var datos = new GuardarMateria(Datos.Codigo, Datos.Nombre, Datos.IdAreaAcademica, Datos.Descripcion, Datos.CargaHorariaSemanal);
            if (Id.HasValue) await service.ActualizarMateriaAsync(Id.Value, datos, ct);
            else await service.CrearMateriaAsync(datos, ct);
            Mensaje = Id.HasValue ? "Los cambios de la materia se guardaron." : "La materia se registró correctamente.";
            return RedirectToPage("Index");
        }
        catch (ErrorAcademico error) { if (!RegistrarError(error)) return NotFound(); return Page(); }
    }
}

public sealed class MateriaEntrada
{
    [Required(ErrorMessage = "Ingrese el código."), StringLength(15, ErrorMessage = "El código admite hasta 15 caracteres.")]
    public string Codigo { get; set; } = "";
    [Required(ErrorMessage = "Ingrese el nombre."), StringLength(80, ErrorMessage = "El nombre admite hasta 80 caracteres.")]
    public string Nombre { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un área válida.")] public int? IdAreaAcademica { get; set; }
    [StringLength(250, ErrorMessage = "La descripción admite hasta 250 caracteres.")] public string? Descripcion { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "La carga horaria debe ser mayor que cero.")] public int CargaHorariaSemanal { get; set; } = 1;
}
