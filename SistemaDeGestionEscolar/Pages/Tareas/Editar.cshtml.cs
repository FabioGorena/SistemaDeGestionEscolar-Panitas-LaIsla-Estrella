using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Comun;
using SistemaDeGestionEscolar.Servicios.Tareas;

namespace SistemaDeGestionEscolar.Pages.Tareas;

/// <summary>UC3 8.a - Editar una tarea publicada antes de su fecha de entrega.</summary>
public class EditarModel(UsuarioActual usuario, AsignacionTareaService servicio) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public EntradaTareaForm Entrada { get; set; } = new();

    public TareaVista? Tarea { get; private set; }
    public AsignacionInfo? Asignacion { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var ok = await IntentarAsync(async () =>
        {
            var (tarea, asignacion) = await servicio.ObtenerAsync(usuario.IdPersona ?? 0, Id);
            Tarea = tarea;
            Asignacion = asignacion;
            if (!tarea.PuedeModificar)
                throw new ErrorNegocio("Esta tarea ya no se puede editar: debe estar Publicada y no haber llegado su fecha de entrega.");
            Entrada = new EntradaTareaForm
            {
                Titulo = tarea.Titulo, Descripcion = tarea.Descripcion, FechaEntrega = tarea.FechaEntrega, EsCalificada = tarea.EsCalificada
            };
        });
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        int idAsignacion = 0;
        var ok = await IntentarAsync(async () =>
        {
            var persona = usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");
            var (tarea, asignacion) = await servicio.ObtenerAsync(persona, Id);
            Tarea = tarea;
            Asignacion = asignacion;
            idAsignacion = tarea.IdAsignacion;
            await servicio.EditarAsync(usuario.IdUsuario, persona, Id,
                new TareaEntrada(tarea.IdAsignacion, Entrada.Titulo, Entrada.Descripcion, Entrada.FechaEntrega, Entrada.EsCalificada));
        });
        if (ok)
        {
            MensajeExito = "Tarea actualizada. Se avisó a los estudiantes del curso.";
            return RedirectToPage("Index", new { IdAsignacion = idAsignacion });
        }
        return Page();
    }
}
