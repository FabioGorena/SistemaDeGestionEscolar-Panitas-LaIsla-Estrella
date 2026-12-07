using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Comun;
using SistemaDeGestionEscolar.Servicios.Tareas;

namespace SistemaDeGestionEscolar.Pages.Tareas;

/// <summary>Lista de tareas del curso, con acceso a editar, anular y descargar el adjunto.</summary>
public class IndexModel(UsuarioActual usuario, AsignacionTareaService servicio, ContextoAcademicoService contexto) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? IdAsignacion { get; set; }

    public bool SinAsignaciones { get; private set; }
    public List<AsignacionInfo> Asignaciones { get; private set; } = [];
    public List<TareaVista> Tareas { get; private set; } = [];

    public async Task OnGetAsync() => await CargarAsync();

    public async Task<IActionResult> OnPostAnularAsync(int idTarea)
    {
        var ok = await IntentarAsync(async () =>
        {
            var persona = usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");
            await servicio.AnularAsync(usuario.IdUsuario, persona, idTarea);
        });
        if (ok)
        {
            MensajeExito = "La tarea fue anulada y se avisó a los estudiantes del curso.";
            return RedirectToPage(new { IdAsignacion });
        }
        await CargarAsync();
        return Page();
    }

    public async Task<IActionResult> OnGetDescargarAsync(int id)
    {
        var persona = usuario.IdPersona ?? 0;
        try
        {
            var adjunto = await servicio.ObtenerAdjuntoAsync(persona, id);
            if (adjunto is null) return NotFound("El archivo no existe.");
            return File(adjunto.Contenido, adjunto.TipoContenido, adjunto.Nombre);
        }
        catch (ErrorNegocio)
        {
            return Forbid();
        }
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
            if (IdAsignacion is not null) Tareas = await servicio.ListarAsync(persona, IdAsignacion.Value);
        });
    }
}
