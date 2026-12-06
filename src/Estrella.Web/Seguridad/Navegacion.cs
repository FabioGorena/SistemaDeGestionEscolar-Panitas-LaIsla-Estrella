using Estrella.Application.Acceso;

namespace Estrella.Web.Seguridad;

public static class Politicas
{
    public const string Administracion = "Estrella.Administracion";
    public const string Biblioteca = "Estrella.Biblioteca";
    public const string Solicitudes = "Estrella.Solicitudes";
    public const string Portal = "Estrella.Portal";
}

public sealed record Pantalla(string Pagina, string Ruta, string Politica, bool ConId = false, bool IdOpcional = false);

public static class Navegacion
{
    public static IReadOnlyList<Pantalla> Pantallas { get; } = Array.AsReadOnly<Pantalla>(
    [
        new("/Index", "/", Politicas.Administracion),
        new("/Estrella/Recursos/Index", "/Estrella/Recursos", Politicas.Administracion),
        new("/Estrella/Recursos/Formulario", "/Estrella/Recursos/Formulario", Politicas.Administracion, true, true),
        new("/Estrella/Catalogo/Index", "/Estrella/Catalogo", Politicas.Portal),
        new("/Estrella/Solicitudes/Nueva", "/Estrella/Solicitudes/Nueva", Politicas.Solicitudes, true),
        new("/Estrella/Solicitudes/Index", "/Estrella/Solicitudes", Politicas.Solicitudes),
        new("/Estrella/Prestamos", "/Estrella/Prestamos", Politicas.Biblioteca),
        new("/Estrella/Devoluciones", "/Estrella/Devoluciones", Politicas.Biblioteca, true, true),
        new("/Estrella/Historial/Personal", "/Estrella/Historial/Personal", Politicas.Portal),
        new("/Estrella/Historial/General", "/Estrella/Historial/General", Politicas.Administracion),
        new("/Estrella/Uso/Index", "/Estrella/Uso", Politicas.Administracion),
        new("/Estrella/Uso/Detalle", "/Estrella/Uso/Detalle", Politicas.Administracion, true),
        new("/Estrella/Multas", "/Estrella/Multas", Politicas.Administracion),
        new("/Estrella/ReglasMulta", "/Estrella/ReglasMulta", Politicas.Administracion),
        new("/Estrella/Notificaciones", "/Estrella/Notificaciones", Politicas.Portal),
        new("/Estrella/Alertas", "/Estrella/Alertas", Politicas.Administracion)
    ]);

    public static string Inicio(string? rol) => rol is RolesEstrella.Estudiante or RolesEstrella.Docente ? "/Estrella/Catalogo/Index" : "/Index";

    public static string[] Roles(string politica) => politica switch
    {
        Politicas.Administracion => [RolesEstrella.Director, RolesEstrella.Bibliotecario],
        Politicas.Biblioteca => [RolesEstrella.Bibliotecario],
        Politicas.Solicitudes => [RolesEstrella.Bibliotecario, RolesEstrella.Docente, RolesEstrella.Estudiante],
        Politicas.Portal => [RolesEstrella.Estudiante, RolesEstrella.Docente],
        _ => []
    };

    public static bool PuedeVolver(string ruta, string rol)
    {
        var path = ruta.TrimEnd('/');
        if (path.Length == 0)
            path = "/";

        foreach (var pantalla in Pantallas.Where(p => Roles(p.Politica).Contains(rol)))
        {
            if (path.Equals(pantalla.Ruta, StringComparison.OrdinalIgnoreCase)
                && (!pantalla.ConId || pantalla.IdOpcional))
            {
                return pantalla.Pagina != "/Estrella/Recursos/Formulario" || rol == RolesEstrella.Bibliotecario;
            }

            if (pantalla.ConId && path.StartsWith(pantalla.Ruta + "/", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(path.AsSpan(pantalla.Ruta.Length + 1), out var id) && id > 0)
            {
                return true;
            }
        }

        return false;
    }
}
