using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Autorizaciones;

namespace SistemaDeGestionEscolar.Pages.Profesor;

/// <summary>Estado de las solicitudes que el profesor envió al Director.</summary>
public class MisSolicitudesModel(UsuarioActual usuario, SolicitudAutorizacionService servicio) : PaginaBase
{
    public List<SolicitudVista> Solicitudes { get; private set; } = [];

    public async Task OnGetAsync() => Solicitudes = await servicio.ListarAsync(usuario.IdUsuario, null, 100);
}
