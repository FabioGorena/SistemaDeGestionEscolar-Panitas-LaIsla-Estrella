using System.Data;
using Microsoft.Data.SqlClient;

namespace SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Data;

public sealed record GestionConsulta(int IdGestion, int Anio, string Estado);
public sealed record OcupacionParalelo(int IdParalelo, int Inscritos);

/// <summary>Consulta de cupos; cuenta únicamente inscripciones pendientes o activas de la gestión elegida.</summary>
public sealed class ConsultaOcupacion(string connectionString)
{
    public async Task<IReadOnlyList<GestionConsulta>> GestionesAsync(CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = new SqlCommand("SELECT idGestion,anio,estado FROM dbo.GestionAcademica ORDER BY CASE WHEN estado=N'EnCurso' THEN 0 ELSE 1 END,anio DESC", connection);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<GestionConsulta>();
        while (await reader.ReadAsync(ct)) result.Add(new(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2)));
        return result;
    }

    public async Task<IReadOnlyList<OcupacionParalelo>> ParalelosAsync(int gestion, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = new SqlCommand("""
            SELECT idParalelo,COUNT(*) FROM dbo.Inscripcion
            WHERE idGestion=@gestion AND estado IN(N'Pendiente',N'Activa') GROUP BY idParalelo
            """, connection);
        command.Parameters.Add("@gestion", SqlDbType.Int).Value = gestion;
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<OcupacionParalelo>();
        while (await reader.ReadAsync(ct)) result.Add(new(reader.GetInt32(0), reader.GetInt32(1)));
        return result;
    }
}
