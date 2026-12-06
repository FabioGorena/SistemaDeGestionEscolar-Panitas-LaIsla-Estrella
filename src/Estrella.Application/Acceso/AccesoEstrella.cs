namespace Estrella.Application.Acceso;

public static class RolesEstrella
{
    public const string Docente = "Docente";
    public const string Estudiante = "Estudiante";
    public const string Director = "Director";
    public const string Bibliotecario = "Bibliotecario";
}

public sealed record IdentidadEstrella(int IdUsuario, int IdPersona, string Nombre, string Rol);

public sealed record CuentaEstrella(
    int IdUsuario,
    int? IdPersona,
    string Nombre,
    string Rol,
    string EstadoUsuario,
    bool PersonaActiva,
    bool EstudianteActivo,
    string? TipoPersonalActivo);

public sealed record CredencialEstrella(CuentaEstrella Cuenta, string Hash);

public interface ICuentasEstrella
{
    Task<IReadOnlyList<CredencialEstrella>> BuscarCredencialesAsync(string usuarioOCorreo, CancellationToken ct);
    Task<CuentaEstrella?> BuscarCuentaAsync(int idUsuario, CancellationToken ct);
}

public interface IHashContrasenas
{
    string Crear(IdentidadEstrella identidad, string contrasena);
    bool Verificar(IdentidadEstrella identidad, string hash, string contrasena);
}

public sealed class AccesoEstrella(ICuentasEstrella cuentas, IHashContrasenas hashes)
{
    public async Task<IdentidadEstrella?> AutenticarAsync(string usuarioOCorreo, string contrasena, CancellationToken ct)
    {
        var coincidencias = await cuentas.BuscarCredencialesAsync(usuarioOCorreo.Trim(), ct);
        if (coincidencias.Count != 1)
            return null;

        var credencial = coincidencias[0];
        var identidad = ObtenerIdentidad(credencial.Cuenta);
        return identidad is not null && hashes.Verificar(identidad, credencial.Hash, contrasena) ? identidad : null;
    }

    public async Task<IdentidadEstrella?> RevalidarAsync(int idUsuario, CancellationToken ct) =>
        ObtenerIdentidad(await cuentas.BuscarCuentaAsync(idUsuario, ct));

    private static IdentidadEstrella? ObtenerIdentidad(CuentaEstrella? cuenta)
    {
        if (cuenta is not { IdPersona: int idPersona, PersonaActiva: true, EstadoUsuario: "Activo" })
            return null;

        var perfilActivo = cuenta.Rol switch
        {
            RolesEstrella.Estudiante => cuenta.EstudianteActivo,
            RolesEstrella.Docente => cuenta.TipoPersonalActivo == "Docente",
            RolesEstrella.Director => cuenta.TipoPersonalActivo == "Directivo",
            RolesEstrella.Bibliotecario => cuenta.TipoPersonalActivo == "Apoyo",
            _ => false
        };

        return perfilActivo ? new(cuenta.IdUsuario, idPersona, cuenta.Nombre, cuenta.Rol) : null;
    }
}
