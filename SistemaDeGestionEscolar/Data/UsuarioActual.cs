using System.Data;
using Microsoft.Data.SqlClient;

namespace SistemaDeGestionEscolar.Data;

/// <summary>
/// Usuario que opera el sistema. El módulo de Seguridad (inicio de sesión) no forma parte de CU07/CU08,
/// por eso el usuario se toma de la configuración Sesion:IdUsuario (por defecto 1, la Directora General
/// en los datos de prueba). Cuando exista el inicio de sesión, solo cambia esta clase.
/// </summary>
public class UsuarioActual
{
    private readonly ConexionSql _conexion;
    private (string nombre, string rol)? _datos;

    public UsuarioActual(ConexionSql conexion, IConfiguration configuracion)
    {
        _conexion = conexion;
        IdUsuario = configuracion.GetValue("Sesion:IdUsuario", 1);
    }

    public int IdUsuario { get; }

    public async Task<(string nombre, string rol)> ObtenerDatosAsync(CancellationToken ct = default)
    {
        if (_datos is not null) return _datos.Value;
        try
        {
            await using var cn = await _conexion.AbrirAsync(ct);
            await using var cmd = new SqlCommand("""
                SELECT COALESCE(p.nombres + N' ' + p.apellidos, u.nombreUsuario), r.nombre
                FROM Usuario u JOIN Rol r ON r.idRol = u.idRol
                LEFT JOIN Persona p ON p.idPersona = u.idPersona
                WHERE u.idUsuario = @id
                """, cn);
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = IdUsuario;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            _datos = await r.ReadAsync(ct) ? (r.GetString(0), r.GetString(1)) : ("Usuario", "Sin rol");
        }
        catch (SqlException)
        {
            _datos = ("Sin conexión", "Base de datos no disponible");
        }
        return _datos.Value;
    }
}
