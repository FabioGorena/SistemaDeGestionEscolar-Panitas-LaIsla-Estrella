using Microsoft.Data.SqlClient;

namespace SistemaDeGestionEscolar.Modulos.Inscripciones.Data;

/// <summary>
/// Acceso a SQL Server (base GestionEscolar3Grupos) para CU05 y CU06.
/// Usa la cadena ConnectionStrings:GestionEscolar, la misma del resto de módulos.
/// </summary>
public class BaseDatosInscripciones(IConfiguration configuracion)
{
    public async Task<SqlConnection> AbrirAsync(CancellationToken ct)
    {
        var cadena = configuracion.GetConnectionString("GestionEscolar")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:GestionEscolar en appsettings.json.");
        var cn = new SqlConnection(cadena);
        await cn.OpenAsync(ct);
        return cn;
    }

    public static SqlCommand Comando(SqlConnection cn, SqlTransaction? tx, string sql,
        params (string Nombre, object? Valor)[] parametros)
    {
        var cmd = new SqlCommand(sql, cn, tx);
        foreach (var (nombre, valor) in parametros)
            cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        return cmd;
    }

    public static async Task<T?> UnoAsync<T>(SqlConnection cn, SqlTransaction? tx, string sql,
        Func<SqlDataReader, T> mapear, CancellationToken ct, params (string, object?)[] parametros)
    {
        await using var cmd = Comando(cn, tx, sql, parametros);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? mapear(r) : default;
    }

    public static async Task<List<T>> ListaAsync<T>(SqlConnection cn, SqlTransaction? tx, string sql,
        Func<SqlDataReader, T> mapear, CancellationToken ct, params (string, object?)[] parametros)
    {
        await using var cmd = Comando(cn, tx, sql, parametros);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var lista = new List<T>();
        while (await r.ReadAsync(ct)) lista.Add(mapear(r));
        return lista;
    }

    public static async Task<int> EnteroAsync(SqlConnection cn, SqlTransaction? tx, string sql,
        CancellationToken ct, params (string, object?)[] parametros)
    {
        await using var cmd = Comando(cn, tx, sql, parametros);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public static async Task EjecutarAsync(SqlConnection cn, SqlTransaction? tx, string sql,
        CancellationToken ct, params (string, object?)[] parametros)
    {
        await using var cmd = Comando(cn, tx, sql, parametros);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public static string? Texto(SqlDataReader r, string columna)
    {
        var i = r.GetOrdinal(columna);
        return r.IsDBNull(i) ? null : r.GetString(i);
    }

    public static DateOnly? Fecha(SqlDataReader r, string columna)
    {
        var i = r.GetOrdinal(columna);
        return r.IsDBNull(i) ? null : DateOnly.FromDateTime(r.GetDateTime(i));
    }

    /// <summary>Convierte cadenas vacías en null y recorta espacios.</summary>
    public static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
