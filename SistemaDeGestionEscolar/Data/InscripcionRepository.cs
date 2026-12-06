using System.Data;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Data;

/// <summary>Acceso a datos de inscripciones (CU07) sobre SQL Server.</summary>
public class InscripcionRepository
{
    private readonly ConexionSql _conexion;

    public InscripcionRepository(ConexionSql conexion) => _conexion = conexion;

    internal const string SelectInscripcion = """
        SELECT i.idInscripcion, i.fechaInscripcion, i.estado, i.pagoInicial, i.documentacionCompleta,
               i.motivoAnulacion, i.fechaAnulacion,
               e.idPersona AS idEstudiante, p.ci, p.nombres, p.apellidos, e.codigoRude, e.estado AS estadoEstudiante,
               g.idGestion, g.anio, g.fechaInicio, g.fechaInicioClases, g.fechaFin, g.estado AS estadoGestion,
               pa.idParalelo, pa.letra, pa.cupoMaximo, c.nombre AS curso, c.nivel, t.nombre AS turno,
               (SELECT COUNT(*) FROM Inscripcion x
                 WHERE x.idParalelo = i.idParalelo AND x.idGestion = i.idGestion
                   AND x.estado IN (N'Pendiente', N'Activa')) AS inscritosParalelo
        FROM Inscripcion i
        JOIN Estudiante e       ON e.idPersona = i.idEstudiante
        JOIN Persona p          ON p.idPersona = e.idPersona
        JOIN GestionAcademica g ON g.idGestion = i.idGestion
        JOIN Paralelo pa        ON pa.idParalelo = i.idParalelo
        JOIN Curso c            ON c.idCurso = pa.idCurso
        JOIN Turno t            ON t.idTurno = pa.idTurno
        """;

    public async Task<IReadOnlyList<GestionAcademica>> ListarGestionesAsync(CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand(
            "SELECT idGestion, anio, fechaInicio, fechaInicioClases, fechaFin, estado FROM GestionAcademica ORDER BY anio DESC", cn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var lista = new List<GestionAcademica>();
        while (await r.ReadAsync(ct))
        {
            lista.Add(new GestionAcademica
            {
                IdGestion = r.GetInt32(0),
                Anio = r.GetInt32(1),
                FechaInicio = r.GetDateTime(2),
                FechaInicioClases = r.GetDateTime(3),
                FechaFin = r.GetDateTime(4),
                Estado = r.GetString(5),
            });
        }
        return lista;
    }

    /// <summary>Inscripciones filtradas por gestión, estado y texto (nombre, apellido, CI, RUDE o código INS).</summary>
    public async Task<IReadOnlyList<Inscripcion>> ListarAsync(int? idGestion, string? estado, string? buscar, CancellationToken ct = default)
    {
        var sql = SelectInscripcion + """

            WHERE (@idGestion IS NULL OR i.idGestion = @idGestion)
              AND (@estado IS NULL OR i.estado = @estado)
              AND (@buscar IS NULL
                   OR p.ci LIKE @patron OR e.codigoRude LIKE @patron
                   OR (p.nombres + N' ' + p.apellidos) LIKE @patron
                   OR (p.apellidos + N' ' + p.nombres) LIKE @patron
                   OR (p.apellidos + N', ' + p.nombres) LIKE @patron
                   OR (N'INS-' + CAST(g.anio AS NVARCHAR(4)) + N'-' + RIGHT(N'0000' + CAST(i.idInscripcion AS NVARCHAR(10)), 5)) LIKE @patron)
            ORDER BY g.anio DESC, p.apellidos, p.nombres
            """;
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@idGestion", SqlDbType.Int).Value = (object?)idGestion ?? DBNull.Value;
        cmd.Parameters.Add("@estado", SqlDbType.NVarChar, 20).Value = (object?)estado ?? DBNull.Value;
        var texto = string.IsNullOrWhiteSpace(buscar) ? null : buscar.Trim();
        cmd.Parameters.Add("@buscar", SqlDbType.NVarChar, 120).Value = (object?)texto ?? DBNull.Value;
        cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 130).Value = texto is null ? DBNull.Value : $"%{EscaparLike(texto)}%";
        return await LeerInscripcionesAsync(cmd, ct);
    }

    public async Task<Inscripcion?> ObtenerAsync(int idInscripcion, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand(SelectInscripcion + "\nWHERE i.idInscripcion = @id", cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idInscripcion;
        return (await LeerInscripcionesAsync(cmd, ct)).FirstOrDefault();
    }

    /// <summary>Ejecuta sp_AnularInscripcion (valida estado, periodo y motivo, y registra auditoría).</summary>
    public async Task AnularAsync(int idInscripcion, string motivo, int idUsuario, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand("sp_AnularInscripcion", cn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.Add("@idInscripcion", SqlDbType.Int).Value = idInscripcion;
        cmd.Parameters.Add("@motivo", SqlDbType.NVarChar, 300).Value = motivo;
        cmd.Parameters.Add("@idUsuario", SqlDbType.Int).Value = idUsuario;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Préstamos de biblioteca sin cerrar del estudiante (módulo Estrella).</summary>
    public async Task<int> ContarPrestamosPendientesAsync(int idEstudiante, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand("""
            SELECT COUNT(*) FROM Prestamo
            WHERE idPersonaPrestatario = @id AND estado IN (N'Prestado', N'Vencido', N'DevueltoParcial')
            """, cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idEstudiante;
        return (int)(await cmd.ExecuteScalarAsync(ct))!;
    }

    internal static async Task<IReadOnlyList<Inscripcion>> LeerInscripcionesAsync(SqlCommand cmd, CancellationToken ct)
    {
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var lista = new List<Inscripcion>();
        while (await r.ReadAsync(ct)) lista.Add(MapearInscripcion(r));
        return lista;
    }

    internal static Inscripcion MapearInscripcion(SqlDataReader r) => new()
    {
        IdInscripcion = r.GetInt32(r.GetOrdinal("idInscripcion")),
        FechaInscripcion = r.GetDateTime(r.GetOrdinal("fechaInscripcion")),
        Estado = r.GetString(r.GetOrdinal("estado")),
        PagoInicial = r.GetDecimal(r.GetOrdinal("pagoInicial")),
        DocumentacionCompleta = r.GetBoolean(r.GetOrdinal("documentacionCompleta")),
        MotivoAnulacion = r.TextoONulo("motivoAnulacion"),
        FechaAnulacion = r.FechaONula("fechaAnulacion"),
        Estudiante = new Estudiante
        {
            IdEstudiante = r.GetInt32(r.GetOrdinal("idEstudiante")),
            Ci = r.GetString(r.GetOrdinal("ci")),
            Nombres = r.GetString(r.GetOrdinal("nombres")),
            Apellidos = r.GetString(r.GetOrdinal("apellidos")),
            CodigoRude = r.GetString(r.GetOrdinal("codigoRude")),
            Estado = r.GetString(r.GetOrdinal("estadoEstudiante")),
        },
        Gestion = new GestionAcademica
        {
            IdGestion = r.GetInt32(r.GetOrdinal("idGestion")),
            Anio = r.GetInt32(r.GetOrdinal("anio")),
            FechaInicio = r.GetDateTime(r.GetOrdinal("fechaInicio")),
            FechaInicioClases = r.GetDateTime(r.GetOrdinal("fechaInicioClases")),
            FechaFin = r.GetDateTime(r.GetOrdinal("fechaFin")),
            Estado = r.GetString(r.GetOrdinal("estadoGestion")),
        },
        IdParalelo = r.GetInt32(r.GetOrdinal("idParalelo")),
        Paralelo = r.GetString(r.GetOrdinal("letra")),
        CupoMaximo = r.GetInt32(r.GetOrdinal("cupoMaximo")),
        Curso = r.GetString(r.GetOrdinal("curso")),
        Nivel = r.GetString(r.GetOrdinal("nivel")),
        Turno = r.GetString(r.GetOrdinal("turno")),
        InscritosParalelo = r.GetInt32(r.GetOrdinal("inscritosParalelo")),
    };

    internal static string EscaparLike(string texto) =>
        texto.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
}
