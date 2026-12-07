using System.Globalization;
using System.Security.Claims;
using Estrella.Application.Acceso;
using Estrella.Application.Recursos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Estrella.Web.Seguridad;

internal sealed class SesionCookie(AccesoEstrella acceso) : CookieAuthenticationEvents
{
    public const string IdUsuario = "idUsuario";
    public const string IdPersona = "idPersona";

    public static int? PersonaDe(ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(IdPersona), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id : null;

    public static int? UsuarioDe(ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(IdUsuario), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id : null;

    public static OperadorRecursos OperadorRecursosDe(ClaimsPrincipal usuario) =>
        new(UsuarioDe(usuario), usuario.FindFirstValue(ClaimTypes.Role));

    public static ClaimsPrincipal CrearPrincipal(IdentidadEstrella identidad) =>
        new(new ClaimsIdentity(
        [
            new(IdUsuario, identidad.IdUsuario.ToString(CultureInfo.InvariantCulture)),
            new(IdPersona, identidad.IdPersona.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, identidad.Nombre),
            new(ClaimTypes.Role, identidad.Rol)
        ], CookieAuthenticationDefaults.AuthenticationScheme));

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        if (principal is not null && int.TryParse(principal.FindFirstValue(IdUsuario), out var idUsuario)
            && int.TryParse(principal.FindFirstValue(IdPersona), out var idPersona))
        {
            var actual = await acceso.RevalidarAsync(idUsuario, context.HttpContext.RequestAborted);
            if (actual is not null && actual.IdPersona == idPersona && principal.IsInRole(actual.Rol))
                return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
