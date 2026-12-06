using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Autorizaciones;

namespace SistemaDeGestionEscolar.Pages.Director;

/// <summary>El Director aprueba o rechaza las solicitudes de autorización (UC2, UC6 y UC7).</summary>
public class SolicitudesModel(UsuarioActual usuario, SolicitudAutorizacionService servicio) : PaginaBase
{
    public List<SolicitudVista> Pendientes { get; private set; } = [];
    public List<SolicitudVista> Historial { get; private set; } = [];

    public async Task OnGetAsync() => await CargarAsync();

    public async Task<IActionResult> OnPostResolverAsync(int idSolicitud, string decision, string? comentario)
    {
        var aprobar = decision == "aprobar";
        var ok = await IntentarAsync(() => servicio.ResolverAsync(usuario.IdUsuario, idSolicitud, aprobar, comentario));
        if (ok)
        {
            MensajeExito = $"Solicitud {(aprobar ? "aprobada" : "rechazada")}. Se avisó al profesor.";
            return RedirectToPage();
        }
        await CargarAsync();
        return Page();
    }

    private async Task CargarAsync()
    {
        var todas = await servicio.ListarAsync(null, null, 100);
        Pendientes = todas.Where(s => s.Estado == "Pendiente").OrderBy(s => s.FechaSolicitud).ToList();
        Historial = todas.Where(s => s.Estado != "Pendiente").OrderByDescending(s => s.FechaRespuesta).ToList();
    }
}
