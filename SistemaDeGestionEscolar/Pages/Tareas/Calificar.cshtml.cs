using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Pages.Calificaciones;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Calificaciones;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages.Tareas;

public class CalificarModel(UsuarioActual usuario, RegistroCalificacionesService registro,
    ILogger<CalificarModel> logger) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? IdTarea { get; set; }
    [BindProperty(SupportsGet = true)] public int? IdPeriodo { get; set; }
    [BindProperty] public EntradaGrilla Entrada { get; set; } = new();

    public List<TareaCalificable> Tareas { get; private set; } = [];
    public GrillaTarea? Grilla { get; private set; }
    private int Persona => usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");

    public Task OnGetAsync(CancellationToken ct) => CargarAsync(ct);

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        try
        {
            if (ModelState.IsValid && await IntentarAsync(async () =>
            {
                var resultado = await registro.GuardarTareaAsync(usuario.IdUsuario, Persona, IdTarea ?? 0, IdPeriodo ?? 0,
                    Entrada.Notas, Entrada.Observaciones, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
                MensajeExito = resultado.Registradas == 0 ? "Estas notas ya habían sido registradas."
                    : resultado.RequiereAutorizacion ? $"{resultado.Registradas} notas enviadas a autorización del Director."
                    : $"{resultado.Registradas} notas publicadas.";
            }))
                return RedirectToPage(new { IdTarea, IdPeriodo });
            MensajeError ??= "Revise los datos de la grilla.";
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException or TimeoutException)
        {
            logger.LogError(ex, "No se pudo confirmar el guardado de las notas de la tarea {IdTarea}", IdTarea);
            MensajeError = "No se pudo confirmar el guardado. Puede volver a intentar con las mismas notas.";
        }
        await CargarAsync(ct);
        return Page();
    }

    private async Task CargarAsync(CancellationToken ct)
    {
        await IntentarAsync(async () => Tareas = await registro.TareasDelProfesorAsync(Persona, ct));
        if (IdTarea is not int id) return;

        var errorGuardado = MensajeError;
        await IntentarAsync(async () => Grilla = await registro.ConsultarTareaAsync(Persona, id, IdPeriodo, ct));
        MensajeError = errorGuardado ?? MensajeError;
    }
}
