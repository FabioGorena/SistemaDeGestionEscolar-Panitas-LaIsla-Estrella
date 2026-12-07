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
    [BindProperty(SupportsGet = true)] public int? Seleccion { get; set; }
    [BindProperty(SupportsGet = true)] public string? Buscar { get; set; }
    [BindProperty(SupportsGet = true)] public string? Evaluacion { get; set; }
    [BindProperty(SupportsGet = true)] public bool Solicitud { get; set; }
    [BindProperty] public EntradaModificacion Entrada { get; set; } = new();

    public bool SinAsignaciones { get; private set; }
    public List<AsignacionInfo> Asignaciones { get; private set; } = [];
    public List<ItemSeleccion> Periodos { get; private set; } = [];
    public List<NotaListado> Notas { get; private set; } = [];
    public DetalleNotasEstudiante? Detalle { get; private set; }
    public CalificacionVista? NotaSeleccionada { get; private set; }
    public ResultadoModificacion? Resultado { get; private set; }
    public int? Gestion { get; private set; }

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
            if (!detalle.Calificaciones.Any(c => c.IdCalificacion == Entrada.IdCalificacion))
                throw new ErrorNegocio("La calificación no corresponde a los filtros seleccionados.");
            resultado = detalle.PeriodoCerrado
                ? await servicio.SolicitarAsync(usuario.IdUsuario, persona, Entrada.IdCalificacion, Entrada.NotaNueva, Entrada.Motivo)
                : await servicio.ModificarAsync(usuario.IdUsuario, persona, Entrada.IdCalificacion, Entrada.NotaNueva, Entrada.Motivo);
        });
        if (ok)
        {
            GuardarTemporal("Resultado", resultado);
            return RedirectToPage(new { IdAsignacion, IdPeriodo, IdInscripcion, Seleccion = Entrada.IdCalificacion, Buscar, Evaluacion });
        }
        Seleccion = Entrada.IdCalificacion;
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
            Gestion = (await contexto.GestionVigenteAsync()).Anio;
            if (IdAsignacion is null || IdPeriodo is null) return;
            Notas = await servicio.BuscarAsync(persona, IdAsignacion.Value, IdPeriodo.Value, Buscar, Evaluacion, HttpContext.RequestAborted);
            if (Seleccion is int seleccion)
                IdInscripcion = Notas.FirstOrDefault(n => n.Id == seleccion)?.IdInscripcion ?? IdInscripcion;
            if (IdInscripcion is null) return;
            Detalle = await servicio.ConsultarAsync(persona, IdAsignacion.Value, IdPeriodo.Value, IdInscripcion.Value);
            NotaSeleccionada = Seleccion is int idNota ? Detalle.Calificaciones.FirstOrDefault(n => n.IdCalificacion == idNota)
                : Detalle.Calificaciones.FirstOrDefault();
        });
    }

    public SelectList OpcionesAsignacion => new(Asignaciones, nameof(AsignacionInfo.IdAsignacionDocente), nameof(AsignacionInfo.Etiqueta), IdAsignacion);
}
