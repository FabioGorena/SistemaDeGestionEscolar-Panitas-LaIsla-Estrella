using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Calificaciones;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages.Calificaciones;

public class EntradaGrilla
{
    public Dictionary<int, string?> Notas { get; set; } = [];
    public Dictionary<int, string?> Observaciones { get; set; } = [];
}

public class RegistrarModel(UsuarioActual usuario, ContextoAcademicoService contexto,
    ModificacionCalificacionService modificacion, RegistroCalificacionesService registro,
    ILogger<RegistrarModel> logger) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? Asignacion { get; set; }
    [BindProperty(SupportsGet = true)] public int? Periodo { get; set; }
    [BindProperty(SupportsGet = true)] public int Tipo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Descripcion { get; set; }
    [BindProperty] public EntradaGrilla Entrada { get; set; } = new();

    public List<AsignacionInfo> Asignaciones { get; private set; } = [];
    public List<ItemSeleccion> Periodos { get; private set; } = [];
    public List<ItemSeleccion> Tipos { get; private set; } = [];
    public GrillaNotas? Grilla { get; private set; }
    public bool GuardadoIncierto { get; private set; }
    public int? Gestion { get; private set; }
    private int Persona => usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");

    public Task OnGetAsync(CancellationToken ct) => CargarAsync(ct);

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        try
        {
            if (ModelState.IsValid && await IntentarAsync(async () =>
            {
                var resultado = await registro.GuardarAsync(usuario.IdUsuario, Persona, Asignacion ?? 0, Periodo ?? 0,
                    Tipo, Descripcion, Entrada.Notas, Entrada.Observaciones, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
                MensajeExito = resultado.Registradas == 0 ? "Estas notas ya habían sido registradas."
                    : resultado.RequiereAutorizacion ? $"{resultado.Registradas} notas enviadas a autorización del Director."
                    : $"{resultado.Registradas} notas publicadas.";
            }))
                return RedirectToPage(new { Asignacion, Periodo, Tipo, Descripcion });
            MensajeError ??= "Revise los datos de la grilla.";
            await CargarAsync(ct);
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException or TimeoutException)
        {
            logger.LogError(ex, "Error al guardar la grilla de calificaciones");
            GuardadoIncierto = true;
            MensajeError = "No se pudo confirmar el guardado. Sus notas se conservaron. Puede volver a intentar.";
        }
        return Page();
    }

    private async Task CargarAsync(CancellationToken ct)
    {
        await IntentarAsync(async () =>
        {
            Asignaciones = await contexto.RequerirAsignacionesAsync(Persona, ct);
            Gestion = (await contexto.GestionVigenteAsync(ct)).Anio;
            Periodos = await modificacion.ListarPeriodosAsync(ct);
            if (Asignacion is null || Periodo is null) return;
            Grilla = await registro.ConsultarAsync(Persona, Asignacion.Value, Periodo.Value, Tipo, Descripcion, ct);
            Tipos = await registro.TiposAsync(ct);
        });
    }
}
