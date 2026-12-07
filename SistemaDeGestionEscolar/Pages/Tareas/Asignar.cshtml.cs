using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Comun;
using SistemaDeGestionEscolar.Servicios.Tareas;

namespace SistemaDeGestionEscolar.Pages.Tareas;

public class EntradaTareaForm
{
    public string? Titulo { get; set; }
    public string? Descripcion { get; set; }
    public DateTime? FechaEntrega { get; set; }
    public bool EsCalificada { get; set; } = true;
}

/// <summary>UC3 - Asignar tarea.</summary>
public class AsignarModel(UsuarioActual usuario, AsignacionTareaService servicio, ContextoAcademicoService contexto) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? IdAsignacion { get; set; }
    [BindProperty] public EntradaTareaForm Entrada { get; set; } = new();
    [BindProperty] public List<int> OtrasAsignaciones { get; set; } = [];
    [BindProperty] public IFormFile? Adjunto { get; set; }

    public bool SinAsignaciones { get; private set; }
    public List<AsignacionInfo> Asignaciones { get; private set; } = [];
    public AsignacionInfo? Seleccionada { get; private set; }

    public async Task OnGetAsync() => await CargarAsync();

    public async Task<IActionResult> OnPostAsync()
    {
        List<TareaPublicada> publicadas = [];
        var ok = ModelState.IsValid && await IntentarAsync(async () =>
        {
            var persona = usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");
            publicadas = await servicio.PublicarAsync(usuario.IdUsuario, persona,
                new TareaEntrada(IdAsignacion ?? 0, Entrada.Titulo, Entrada.Descripcion, Entrada.FechaEntrega, Entrada.EsCalificada),
                OtrasAsignaciones, Adjunto);
        });
        if (ok)
        {
            MensajeExito = publicadas.Count == 1
                ? $"Tarea publicada en {publicadas[0].Curso}. Ya es visible para los estudiantes del curso."
                : $"Tarea publicada en {publicadas.Count} cursos: {string.Join("; ", publicadas.Select(p => p.Curso))}.";
            return RedirectToPage("/Tareas/Index", new { IdAsignacion });
        }
        MensajeError ??= "Revise el curso, la fecha y los datos de la tarea.";
        await CargarAsync();
        return Page();
    }

    private async Task CargarAsync()
    {
        await IntentarAsync(async () =>
        {
            var persona = usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");
            Asignaciones = await contexto.AsignacionesDelDocenteAsync(persona);
            if (Asignaciones.Count == 0)
            {
                SinAsignaciones = true;
                MensajeError = ContextoAcademicoService.MensajeSinAsignaciones;
                return;
            }
            if (IdAsignacion is not null)
                Seleccionada = Asignaciones.FirstOrDefault(a => a.IdAsignacionDocente == IdAsignacion)
                    ?? throw new ErrorNegocio("No dicta esa materia en ese curso.");
        });
    }
}
