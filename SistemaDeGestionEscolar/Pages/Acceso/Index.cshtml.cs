using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Seguridad;

namespace SistemaDeGestionEscolar.Pages.Acceso;

public record UsuarioListado(int IdUsuario, string Nombre, string Rol, string NombreUsuario);

/// <summary>Selector de usuario: inicia la sesión con cookie sin contraseña (Seguridad es un módulo simulado).</summary>
public class IndexModel(GestionEscolarContext db, IWebHostEnvironment entorno) : PaginaBase
{
    public List<UsuarioListado> Usuarios { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        if (!entorno.IsDevelopment()) return NotFound();

        await CargarAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int idUsuario)
    {
        if (!entorno.IsDevelopment()) return NotFound();

        var usuario = await db.Usuarios.AsNoTracking().Include(u => u.Rol).Include(u => u.Persona)
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Estado == "Activo");
        if (usuario is null)
        {
            MensajeError = "El usuario no existe o no está activo.";
            await CargarAsync();
            return Page();
        }

        var nombre = usuario.Persona?.NombreCompleto ?? usuario.NombreUsuario;
        var claims = new List<Claim>
        {
            new(Politicas.ClaimIdUsuario, usuario.IdUsuario.ToString()),
            new(Politicas.ClaimNombre, nombre),
            new(Politicas.ClaimRol, usuario.Rol.Nombre),
            new(ClaimTypes.Name, nombre)
        };
        if (usuario.IdPersona is not null) claims.Add(new Claim(Politicas.ClaimIdPersona, usuario.IdPersona.Value.ToString()));

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        return RedirectToPage("/Index");
    }

    public async Task<IActionResult> OnPostSalirAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Acceso/Index");
    }

    private async Task CargarAsync() =>
        Usuarios = await db.Usuarios.AsNoTracking().Where(u => u.Estado == "Activo")
            .OrderBy(u => u.Rol.Nombre).ThenBy(u => u.Persona!.Apellidos)
            .Select(u => new UsuarioListado(u.IdUsuario,
                u.Persona != null ? u.Persona.Nombres + " " + u.Persona.Apellidos : u.NombreUsuario,
                u.Rol.Nombre, u.NombreUsuario)).ToListAsync();
}
