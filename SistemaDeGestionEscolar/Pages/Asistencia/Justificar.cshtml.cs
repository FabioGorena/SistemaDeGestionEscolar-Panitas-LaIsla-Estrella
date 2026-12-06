using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Asistencia;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages.Asistencia;

/// <summary>UC7 - Justificar inasistencia o atraso.</summary>
public class JustificarModel(UsuarioActual usuario, JustificacionService servicio) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? IdParalelo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Texto { get; set; }
    [BindProperty(SupportsGet = true)] public int? IdInscripcion { get; set; }
    [BindProperty] public JustificacionEntrada Entrada { get; set; } = new();
    [BindProperty] public IFormFile? Respaldo { get; set; }

    public List<ParaleloItem> Paralelos { get; private set; } = [];
    public List<EstudianteBusqueda>? Resultados { get; private set; }
    public HistorialEstudiante? Historial { get; private set; }

    private int Persona => usuario.IdPersona ?? throw new ErrorNegocio("Su usuario no está vinculado a una persona.");

    public async Task OnGetAsync() => await CargarAsync();

    public async Task<IActionResult> OnPostJustificarAsync()
    {
        ResultadoJustificacion? resultado = null;
        Entrada.IdInscripcion = IdInscripcion ?? 0;
        var ok = await IntentarAsync(async () =>
            resultado = await servicio.JustificarAsync(usuario.IdUsuario, Persona, usuario.EsDirector, Entrada, Respaldo));
        if (ok && resultado is not null)
        {
            var partes = new List<string>();
            if (resultado.Aprobadas > 0) partes.Add($"{resultado.Aprobadas} justificación(es) registrada(s) y aplicada(s)");
            if (resultado.Pendientes > 0)
                partes.Add($"{resultado.Pendientes} fuera de plazo: se envió la solicitud al Director y queda pendiente");
            MensajeExito = $"{resultado.Estudiante}: {string.Join("; ", partes)}.";
            return RedirectToPage(new { IdInscripcion, IdParalelo, Texto });
        }
        await CargarAsync();
        return Page();
    }

    public async Task<IActionResult> OnGetRespaldoAsync(int id)
    {
        try
        {
            var archivo = await servicio.ObtenerRespaldoAsync(Persona, usuario.EsDirector, id);
            if (archivo is null) return NotFound("El archivo no existe.");
            return File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre);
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
            Paralelos = await servicio.ListarParalelosAsync(Persona, usuario.EsDirector);
            if (IdInscripcion is not null)
                Historial = await servicio.ObtenerHistorialAsync(Persona, usuario.EsDirector, IdInscripcion.Value);
            else if (IdParalelo is not null || !string.IsNullOrWhiteSpace(Texto))
                Resultados = await servicio.BuscarAsync(Persona, usuario.EsDirector, IdParalelo, Texto);
        });
    }
}
