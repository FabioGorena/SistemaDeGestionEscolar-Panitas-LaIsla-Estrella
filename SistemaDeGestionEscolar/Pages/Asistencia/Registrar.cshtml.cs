using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Asistencia;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages.Asistencia;

/// <summary>UC6 - Registrar asistencia de estudiantes.</summary>
public class RegistrarModel(UsuarioActual usuario, RegistroAsistenciaService servicio, IReloj reloj) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? IdBloque { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? Fecha { get; set; }
    [BindProperty(SupportsGet = true)] public bool Elegir { get; set; }
    [BindProperty] public List<MarcaAlumno> Marcas { get; set; } = [];

    // Formulario de registro tardío (2.b)
    [BindProperty] public int? TardioIdBloque { get; set; }
    [BindProperty] public DateOnly? TardioFecha { get; set; }
    [BindProperty] public string? TardioMotivo { get; set; }

    public DateOnly Hoy => reloj.Hoy;
    public TimeOnly HoraActual => TimeOnly.FromDateTime(reloj.Ahora);
    public bool SinClases { get; private set; }
    public ClasesDelProfesor? Clases { get; private set; }
    public List<SolicitudTardia> Solicitudes { get; private set; } = [];
    public HojaAsistencia? Hoja { get; private set; }
    public ResultadoAsistencia? Resultado { get; private set; }

    private int Persona => usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");

    public async Task<IActionResult> OnGetAsync()
    {
        Resultado = TomarTemporal<ResultadoAsistencia>("Resultado");
        if (Resultado is not null) return Page();

        if (IdBloque is not null)
        {
            await IntentarAsync(async () => Hoja = await servicio.PrepararAsync(usuario.IdUsuario, Persona, IdBloque.Value, Fecha ?? Hoy));
            if (Hoja is not null) return Page();
            IdBloque = null;
        }

        await CargarListadoAsync();
        // Paso 2: si hay una sola clase en curso se abre directamente.
        if (!Elegir && Clases is { EnCurso.Count: 1 } && string.IsNullOrEmpty(MensajeError) && string.IsNullOrEmpty(MensajeExito))
            return RedirectToPage(new { IdBloque = Clases.EnCurso[0].IdBloque, Fecha = Formato.FechaIso(Hoy) });
        return Page();
    }

    public async Task<IActionResult> OnPostGuardarAsync()
    {
        ResultadoAsistencia? resultado = null;
        var ok = await IntentarAsync(async () =>
            resultado = await servicio.GuardarAsync(usuario.IdUsuario, Persona, IdBloque ?? 0, Fecha ?? Hoy, Marcas));
        if (ok)
        {
            GuardarTemporal("Resultado", resultado);
            return RedirectToPage(new { IdBloque, Fecha = Formato.FechaIso(Fecha ?? Hoy) });
        }
        await IntentarAsync(async () => Hoja = await servicio.PrepararAsync(usuario.IdUsuario, Persona, IdBloque ?? 0, Fecha ?? Hoy));
        if (Hoja is null) await CargarListadoAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostSolicitarAsync()
    {
        var ok = await IntentarAsync(async () =>
        {
            if (TardioIdBloque is null) throw new ErrorNegocio("Elija la clase.");
            if (TardioFecha is null) throw new ErrorNegocio("Elija la fecha de la clase.");
            await servicio.SolicitarRegistroTardioAsync(usuario.IdUsuario, Persona, TardioIdBloque.Value, TardioFecha.Value, TardioMotivo);
        });
        if (ok)
        {
            MensajeExito = "Solicitud enviada al Director. Cuando la apruebe podrá registrar la asistencia de esa fecha desde esta pantalla.";
            return RedirectToPage(new { Elegir = true });
        }
        IdBloque = null;
        await CargarListadoAsync();
        return Page();
    }

    private async Task CargarListadoAsync()
    {
        await IntentarAsync(async () =>
        {
            try
            {
                Clases = await servicio.ListarClasesAsync(Persona);
            }
            catch (ErrorNegocio ex) when (ex.Message == ContextoAcademicoService.MensajeSinAsignaciones)
            {
                SinClases = true;
                throw;
            }
            Solicitudes = await servicio.ListarSolicitudesTardiasAsync(usuario.IdUsuario);
        });
    }
}
