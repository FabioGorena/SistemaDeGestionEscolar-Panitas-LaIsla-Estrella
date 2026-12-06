using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Autorizaciones;

namespace SistemaDeGestionEscolar.Pages;

public class IndexModel(UsuarioActual usuario, SolicitudAutorizacionService solicitudes) : PaginaBase
{
    public UsuarioActual Usuario => usuario;
    public int Pendientes { get; private set; }

    public async Task OnGetAsync()
    {
        if (usuario.EsDirector) Pendientes = await solicitudes.ContarPendientesAsync();
    }
}
