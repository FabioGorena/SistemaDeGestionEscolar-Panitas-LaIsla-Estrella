using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Calificaciones;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages.Calificaciones;

public class EntradaModificacion
{
    public int IdCalificacion { get; set; }
    public string? NotaNueva { get; set; }
    public string? Motivo { get; set; }
}

/// <summary>UC2 - Modificar calificación.</summary>
public class ModificarModel(UsuarioActual usuario, ModificacionCalificacionService servicio, ContextoAcademicoService contexto) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? IdAsignacion { get; set; }
    [BindProperty(SupportsGet = true)] public int? IdPeriodo { get; set; }
    [BindProperty(SupportsGet = true)] public int? IdInscripcion { get; set; }
    [BindProperty] public EntradaModificacion Entrada { get; set; } = new();

    public bool SinAsignaciones { get; private set; }
    public List<AsignacionInfo> Asignaciones { get; private set; } = [];
    public List<ItemSeleccion> Periodos { get; private set; } = [];
    public List<ItemSeleccion> Estudiantes { get; private set; } = [];
    public DetalleNotasEstudiante? Detalle { get; private set; }
    public ResultadoModificacion? Resultado { get; private set; }

    public async Task OnGetAsync()
    {
        Resultado = TomarTemporal<ResultadoModificacion>("Resultado");
        await CargarAsync();
    }

    public async Task<IActionResult> OnPostModificarAsync()
    {
        ResultadoModificacion? resultado = null;
        var ok = await IntentarAsync(async () =>
        {
            var persona = usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");
            var detalle = await servicio.ConsultarAsync(persona, IdAsignacion ?? 0, IdPeriodo ?? 0, IdInscripcion ?? 0);
            resultado = detalle.PeriodoCerrado
                ? await servicio.SolicitarAsync(usuario.IdUsuario, persona, Entrada.IdCalificacion, Entrada.NotaNueva, Entrada.Motivo)
                : await servicio.ModificarAsync(usuario.IdUsuario, persona, Entrada.IdCalificacion, Entrada.NotaNueva, Entrada.Motivo);
        });
        if (ok)
        {
            GuardarTemporal("Resultado", resultado);
            return RedirectToPage(new { IdAsignacion, IdPeriodo, IdInscripcion });
        }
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
            Periodos = await servicio.ListarPeriodosAsync();
            if (IdAsignacion is null) return;
            Estudiantes = await servicio.ListarEstudiantesAsync(persona, IdAsignacion.Value);
            if (IdPeriodo is null || IdInscripcion is null) return;
            Detalle = await servicio.ConsultarAsync(persona, IdAsignacion.Value, IdPeriodo.Value, IdInscripcion.Value);
        });
    }

    public SelectList OpcionesAsignacion => new(Asignaciones, nameof(AsignacionInfo.IdAsignacionDocente), nameof(AsignacionInfo.Etiqueta), IdAsignacion);
}
