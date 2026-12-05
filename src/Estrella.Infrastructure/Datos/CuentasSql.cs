using Estrella.Application.Acceso;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

internal sealed class CuentasSql(GestionEscolarContext db, ConexionEscolar conexion) : ICuentasEstrella
{
    public Task<IReadOnlyList<CredencialEstrella>> BuscarCredencialesAsync(string usuarioOCorreo, CancellationToken ct) =>
        conexion.ConsultarAsync<IReadOnlyList<CredencialEstrella>>(async () =>
            await (from usuario in db.Usuario.AsNoTracking()
                   where usuario.NombreUsuario == usuarioOCorreo || usuario.IdPersonaNavigation!.Correo == usuarioOCorreo
                   orderby usuario.IdUsuario
                   select new CredencialEstrella(new CuentaEstrella(
                       usuario.IdUsuario, usuario.IdPersona,
                       usuario.IdPersonaNavigation == null ? "" : usuario.IdPersonaNavigation.Nombres + " " + usuario.IdPersonaNavigation.Apellidos,
                       usuario.IdRolNavigation.Nombre, usuario.Estado,
                       usuario.IdPersonaNavigation != null && usuario.IdPersonaNavigation.Activo,
                       db.Estudiante.Any(e => e.IdPersona == usuario.IdPersona && e.Estado == "Activo"),
                       db.Personal.Where(p => p.IdPersona == usuario.IdPersona && p.Estado == "Activo")
                           .Select(p => p.TipoPersonal).FirstOrDefault()), usuario.ContrasenaHash))
                .Take(2).ToListAsync(ct));

    public Task<CuentaEstrella?> BuscarCuentaAsync(int idUsuario, CancellationToken ct) =>
        conexion.ConsultarAsync(() =>
            (from usuario in db.Usuario.AsNoTracking()
             where usuario.IdUsuario == idUsuario
             select new CuentaEstrella(
                 usuario.IdUsuario, usuario.IdPersona,
                 usuario.IdPersonaNavigation == null ? "" : usuario.IdPersonaNavigation.Nombres + " " + usuario.IdPersonaNavigation.Apellidos,
                 usuario.IdRolNavigation.Nombre, usuario.Estado,
                 usuario.IdPersonaNavigation != null && usuario.IdPersonaNavigation.Activo,
                 db.Estudiante.Any(e => e.IdPersona == usuario.IdPersona && e.Estado == "Activo"),
                 db.Personal.Where(p => p.IdPersona == usuario.IdPersona && p.Estado == "Activo")
                     .Select(p => p.TipoPersonal).FirstOrDefault()))
            .SingleOrDefaultAsync(ct));
}
