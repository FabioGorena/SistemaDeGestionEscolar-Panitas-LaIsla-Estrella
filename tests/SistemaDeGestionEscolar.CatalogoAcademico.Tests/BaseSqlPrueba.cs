using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PANITAS_SQL_SCRIPT")))
            Skip = "Defina PANITAS_SQL_SCRIPT con el script de la base compartida para ejecutar sobre SQL Server.";
    }
}

/// <summary>Crea una base desechable con el esquema completo y nunca utiliza la base compartida.</summary>
public sealed class BaseSqlPrueba : IAsyncLifetime
{
    private readonly string name = "PanitasTests_" + Guid.NewGuid().ToString("N");
    private string Master => new SqlConnectionStringBuilder
    {
        DataSource = Environment.GetEnvironmentVariable("PANITAS_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB",
        InitialCatalog = "master",
        IntegratedSecurity = true,
        TrustServerCertificate = true,
        Pooling = false
    }.ConnectionString;
    public string ConnectionString => new SqlConnectionStringBuilder(Master) { InitialCatalog = name }.ConnectionString;
    private bool initialized;
    public async Task InitializeAsync()
    {
        var path = Environment.GetEnvironmentVariable("PANITAS_SQL_SCRIPT");
        if (string.IsNullOrWhiteSpace(path)) return;
        var sql = await File.ReadAllTextAsync(path);
        if (!sql.Contains("CREATE DATABASE GestionEscolar3Grupos;", StringComparison.Ordinal))
            throw new InvalidOperationException("El script no corresponde al esquema esperado.");
        // Todos los CREATE/USE/DROP del script quedan dirigidos al nombre aleatorio de esta prueba.
        sql = sql.Replace("GestionEscolar3Grupos", name, StringComparison.Ordinal);
        await using var connection = new SqlConnection(Master);
        await connection.OpenAsync();
        initialized = true;
        try
        {
            foreach (var batch in Regex.Split(sql, @"^\s*GO\s*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(batch)) continue;
                await using var command = new SqlCommand(batch, connection) { CommandTimeout = 90 };
                await command.ExecuteNonQueryAsync();
            }
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }
    public async Task DisposeAsync()
    {
        if (!initialized) return;
        if (!Regex.IsMatch(name, @"^PanitasTests_[a-f0-9]{32}$")) throw new InvalidOperationException("Nombre de base no permitido.");
        await using var connection = new SqlConnection(Master);
        await connection.OpenAsync();
        await using var command = new SqlCommand($"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END", connection);
        await command.ExecuteNonQueryAsync();
        initialized = false;
    }
}
