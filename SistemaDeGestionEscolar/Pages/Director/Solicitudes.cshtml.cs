using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Autorizaciones;

namespace SistemaDeGestionEscolar.Pages.Director;

/// <summary>El Director aprueba o rechaza las solicitudes de autorización (UC2, UC6 y UC7).</summary>
public class SolicitudesModel(UsuarioActual usuario, SolicitudAutorizacionService servicio) : PaginaBase
{
    public List<SolicitudVista> Pendientes { get; private set; } = [];
    public List<SolicitudVista> Historial { get; private set; } = [];
    public Dictionary<string, int> Totales { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public int? Seleccion { get; set; }
    public string? Comentario { get; private set; }

    public async Task OnGetAsync() => await CargarAsync();

    public async Task<IActionResult> OnPostResolverAsync(int idSolicitud, string decision, string? comentario)
    {
        if (decision is not ("aprobar" or "rechazar")) return BadRequest();
        Seleccion = idSolicitud;
        Comentario = comentario;
        try
        {
            var aprobar = decision == "aprobar";
            if (await IntentarAsync(() => servicio.ResolverAsync(usuario.IdUsuario, idSolicitud, aprobar, comentario)))
            {
                MensajeExito = $"Solicitud {(aprobar ? "aprobada" : "rechazada")}. Se avisó al profesor.";
                return RedirectToPage(new { Seleccion });
            }
        }
        catch (DbUpdateConcurrencyException) { MensajeError = "Otra persona ya respondió la solicitud."; }
        await CargarAsync();
        return Page();
    }

    private async Task CargarAsync()
    {
        var todas = await servicio.ListarAsync(null, null, 100);
        Totales = await servicio.ContarPorEstadoAsync();
        Pendientes = todas.Where(s => s.Estado == "Pendiente").OrderBy(s => s.FechaSolicitud).ToList();
        Historial = todas.Where(s => s.Estado != "Pendiente").OrderByDescending(s => s.FechaRespuesta).ToList();
    }
}
