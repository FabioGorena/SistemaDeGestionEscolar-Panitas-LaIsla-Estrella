using System.Security.Claims;

namespace SistemaDeGestionEscolar.Seguridad;

/// <summary>
/// Datos del usuario con sesión iniciada (módulo Seguridad simulado: la sesión se inicia
/// eligiendo un usuario en /Acceso). Se registra como servicio por solicitud.
/// </summary>
public class UsuarioActual(IHttpContextAccessor accesor)
{
    private ClaimsPrincipal? Principal => accesor.HttpContext?.User;

    public bool EstaAutenticado => Principal?.Identity?.IsAuthenticated == true;

    public int IdUsuario => Entero(Politicas.ClaimIdUsuario)
        ?? throw new InvalidOperationException("No hay una sesión iniciada.");

    public int? IdPersona => Entero(Politicas.ClaimIdPersona);

    public string Nombre => Principal?.FindFirstValue(Politicas.ClaimNombre) ?? string.Empty;

    public string Rol => Principal?.FindFirstValue(Politicas.ClaimRol) ?? string.Empty;

    public bool EsProfesor => Rol == Politicas.RolDocente;

    public bool EsDirector => Rol == Politicas.RolDirector;

    public bool EsSecretaria => Rol == Politicas.RolSecretario;
    public bool EsEstudiante => Rol == Politicas.RolEstudiante;
    public bool EsTutor => Rol == Politicas.RolTutor;

    private int? Entero(string claim) =>
        int.TryParse(Principal?.FindFirstValue(claim), out var valor) ? valor : null;
}
