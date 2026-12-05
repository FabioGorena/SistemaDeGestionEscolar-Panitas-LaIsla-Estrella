using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Estrella.Application;
using Estrella.Application.Acceso;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Estrella.Web.Pages.Cuenta;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IniciarSesionModel(AccesoEstrella acceso) : PageModel
{
    [BindProperty]
    public DatosIngreso Datos { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true
        ? Continuar(User.FindFirstValue(ClaimTypes.Role))
        : Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        IdentidadEstrella? identidad;
        try
        {
            identidad = await acceso.AutenticarAsync(Datos.UsuarioOCorreo, Datos.Contrasena, ct);
        }
        catch (DatosNoDisponiblesException)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            ModelState.AddModelError(string.Empty, "El inicio de sesión no está disponible en este momento.");
            return Page();
        }

        if (identidad is null)
        {
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos.");
            return Page();
        }

        var propiedades = new AuthenticationProperties { IsPersistent = Datos.MantenerSesion };
        if (Datos.MantenerSesion)
            propiedades.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            SesionCookie.CrearPrincipal(identidad), propiedades);
        return Continuar(identidad.Rol);
    }

    private IActionResult Continuar(string? rol)
    {
        if (rol is not null && Url.IsLocalUrl(ReturnUrl))
        {
            var destino = Url.Content(ReturnUrl)!;
            var ruta = destino.Split('?', '#')[0];
            if (PathString.FromUriComponent(ruta).StartsWithSegments(Request.PathBase, out var relativa)
                && Navegacion.PuedeVolver(relativa.Value ?? "/", rol))
            {
                return LocalRedirect(destino);
            }
        }

        return RedirectToPage(Navegacion.Inicio(rol));
    }

    public sealed class DatosIngreso
    {
        [Required(ErrorMessage = "Ingresa tu usuario o correo electrónico.")]
        [StringLength(120, ErrorMessage = "El usuario o correo admite hasta 120 caracteres.")]
        [Display(Name = "Usuario o correo electrónico")]
        public string UsuarioOCorreo { get; set; } = "";

        [Required(ErrorMessage = "Ingresa tu contraseña.")]
        [StringLength(256, ErrorMessage = "La contraseña admite hasta 256 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Contrasena { get; set; } = "";

        [Display(Name = "Mantener sesión activa")]
        public bool MantenerSesion { get; set; }
    }
}
