using Microsoft.Data.SqlClient;

namespace SistemaDeGestionEscolar.Data;

/// <summary>
/// Crea conexiones a la base GestionEscolar3Grupos de SQL Server.
/// La cadena se lee de ConnectionStrings:GestionEscolar (appsettings.json, secretos de usuario
/// o la variable de entorno ConnectionStrings__GestionEscolar).
/// </summary>
public class ConexionSql
{
    private readonly string _cadena;

    public ConexionSql(IConfiguration configuracion)
    {
        _cadena = configuracion.GetConnectionString("GestionEscolar")
            ?? throw new InvalidOperationException(
                "Falta la cadena de conexión 'GestionEscolar' en appsettings.json.");
    }

    public async Task<SqlConnection> AbrirAsync(CancellationToken ct = default)
    {
        var conexion = new SqlConnection(_cadena);
        await conexion.OpenAsync(ct);
        return conexion;
    }
}

internal static class SqlDataReaderExtensions
{
    public static string? TextoONulo(this SqlDataReader r, string columna)
    {
        var i = r.GetOrdinal(columna);
        return r.IsDBNull(i) ? null : r.GetString(i);
    }

    public static DateTime? FechaONula(this SqlDataReader r, string columna)
    {
        var i = r.GetOrdinal(columna);
        return r.IsDBNull(i) ? null : r.GetDateTime(i);
    }

    public static decimal? DecimalONulo(this SqlDataReader r, string columna)
    {
        var i = r.GetOrdinal(columna);
        return r.IsDBNull(i) ? null : Convert.ToDecimal(r.GetValue(i));
    }
}
