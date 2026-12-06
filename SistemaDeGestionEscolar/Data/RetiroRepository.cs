using System.Data;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Data;

/// <summary>Acceso a datos de retiros de estudiantes (CU08) sobre SQL Server.</summary>
public class RetiroRepository
{
    private readonly ConexionSql _conexion;

    public RetiroRepository(ConexionSql conexion) => _conexion = conexion;

    private const string SelectRetiro = """
        SELECT r.idRetiro, r.tipo, r.fecha, r.motivo, r.institucionDestino,
               up.nombres + N' ' + up.apellidos AS usuarioRegistro,
               co.nroConstancia, co.codigoVerificacion,
               i.idInscripcion, i.fechaInscripcion, i.estado, i.pagoInicial, i.documentacionCompleta,
               i.motivoAnulacion, i.fechaAnulacion,
               e.idPersona AS idEstudiante, p.ci, p.nombres, p.apellidos, e.codigoRude, e.estado AS estadoEstudiante,
               g.idGestion, g.anio, g.fechaInicio, g.fechaInicioClases, g.fechaFin, g.estado AS estadoGestion,
               pa.idParalelo, pa.letra, pa.cupoMaximo, c.nombre AS curso, c.nivel, t.nombre AS turno,
               0 AS inscritosParalelo
        FROM Retiro r
        JOIN Inscripcion i      ON i.idInscripcion = r.idInscripcion
        JOIN Estudiante e       ON e.idPersona = i.idEstudiante
        JOIN Persona p          ON p.idPersona = e.idPersona
        JOIN GestionAcademica g ON g.idGestion = i.idGestion
        JOIN Paralelo pa        ON pa.idParalelo = i.idParalelo
        JOIN Curso c            ON c.idCurso = pa.idCurso
        JOIN Turno t            ON t.idTurno = pa.idTurno
        JOIN Usuario u          ON u.idUsuario = r.idUsuarioRegistro
        LEFT JOIN Persona up    ON up.idPersona = u.idPersona
        OUTER APPLY (SELECT TOP (1) c2.nroConstancia, c2.codigoVerificacion
                     FROM Constancia c2
                     WHERE c2.idInscripcion = r.idInscripcion AND c2.tipo = N'Retiro'
                     ORDER BY c2.fechaEmision DESC) co
        """;

    public async Task<IReadOnlyList<Retiro>> ListarAsync(int? idGestion, string? buscar, string? tipo, string? nivel, CancellationToken ct = default)
    {
        var sql = SelectRetiro + """

            WHERE (@idGestion IS NULL OR i.idGestion = @idGestion)
              AND (@tipo IS NULL OR r.tipo = @tipo)
              AND (@nivel IS NULL OR c.nivel = @nivel)
              AND (@buscar IS NULL
                   OR p.ci LIKE @patron OR e.codigoRude LIKE @patron
                   OR (p.nombres + N' ' + p.apellidos) LIKE @patron
                   OR (p.apellidos + N' ' + p.nombres) LIKE @patron
                   OR (p.apellidos + N', ' + p.nombres) LIKE @patron)
            ORDER BY r.fecha DESC, r.idRetiro DESC
            """;
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@idGestion", SqlDbType.Int).Value = (object?)idGestion ?? DBNull.Value;
        cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 20).Value = (object?)tipo ?? DBNull.Value;
        cmd.Parameters.Add("@nivel", SqlDbType.NVarChar, 20).Value = (object?)nivel ?? DBNull.Value;
        var texto = string.IsNullOrWhiteSpace(buscar) ? null : buscar.Trim();
        cmd.Parameters.Add("@buscar", SqlDbType.NVarChar, 120).Value = (object?)texto ?? DBNull.Value;
        cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 130).Value =
            texto is null ? DBNull.Value : $"%{InscripcionRepository.EscaparLike(texto)}%";
        return await LeerAsync(cmd, ct);
    }

    public async Task<Retiro?> ObtenerAsync(int idRetiro, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand(SelectRetiro + "\nWHERE r.idRetiro = @id", cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idRetiro;
        return (await LeerAsync(cmd, ct)).FirstOrDefault();
    }

    /// <summary>Promedio publicado por materia y periodo de todas las inscripciones del estudiante.</summary>
    public async Task<IReadOnlyList<Nota>> ConsultarNotasAsync(int idEstudiante, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand("""
            SELECT m.nombre AS materia, CONCAT(pe.nombre, N' ', g.anio) AS periodo, v.promedio, v.cantidadNotas
            FROM vw_PromedioMateriaPeriodo v
            JOIN Inscripcion i      ON i.idInscripcion = v.idInscripcion
            JOIN Materia m          ON m.idMateria = v.idMateria
            JOIN Periodo pe         ON pe.idPeriodo = v.idPeriodo
            JOIN GestionAcademica g ON g.idGestion = pe.idGestion
            WHERE i.idEstudiante = @id
            ORDER BY g.anio, pe.numero, m.nombre
            """, cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idEstudiante;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var notas = new List<Nota>();
        while (await r.ReadAsync(ct))
        {
            notas.Add(new Nota
            {
                Materia = r.GetString(0),
                Periodo = r.GetString(1),
                Valor = r.IsDBNull(2) ? 0 : r.GetDecimal(2),
                CantidadNotas = r.GetInt32(3),
            });
        }
        return notas;
    }

    public async Task<IReadOnlyList<Comportamiento>> ConsultarComportamientoAsync(int idEstudiante, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand("""
            SELECT idComportamiento, fecha, descripcion FROM Comportamiento
            WHERE idEstudiante = @id ORDER BY fecha DESC
            """, cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idEstudiante;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var lista = new List<Comportamiento>();
        while (await r.ReadAsync(ct))
            lista.Add(new Comportamiento { IdComportamiento = r.GetInt32(0), Fecha = r.GetDateTime(1), Descripcion = r.GetString(2) });
        return lista;
    }

    /// <summary>Asistencia (presente o atraso) sobre el total de registros de la inscripción.</summary>
    public async Task<decimal?> PorcentajeAsistenciaAsync(int idInscripcion, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand("""
            SELECT CAST(100.0 * SUM(CASE WHEN estado IN (N'Presente', N'Atraso') THEN 1 ELSE 0 END)
                        / NULLIF(COUNT(*), 0) AS DECIMAL(5,1))
            FROM AsistenciaEstudiante WHERE idInscripcion = @id
            """, cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idInscripcion;
        var valor = await cmd.ExecuteScalarAsync(ct);
        return valor is DBNull or null ? null : Convert.ToDecimal(valor);
    }

    /// <summary>Préstamos sin cerrar y restricciones vigentes en biblioteca (módulo Estrella).</summary>
    public async Task<(int prestamos, int restricciones)> SolvenciaBibliotecaAsync(int idEstudiante, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var cmd = new SqlCommand("""
            SELECT
              (SELECT COUNT(*) FROM Prestamo
                WHERE idPersonaPrestatario = @id AND estado IN (N'Prestado', N'Vencido', N'DevueltoParcial')),
              (SELECT COUNT(*) FROM Restriccion
                WHERE idPersona = @id AND estado = N'Vigente' AND (fechaFin IS NULL OR fechaFin > SYSDATETIME()))
            """, cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idEstudiante;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);
        return (r.GetInt32(0), r.GetInt32(1));
    }

    /// <summary>
    /// Ejecuta sp_RegistrarRetiro (crea el retiro, marca la inscripción como Retirada, actualiza el estado
    /// del estudiante, elimina su historial de comportamiento, emite la constancia y audita) y ajusta la
    /// fecha efectiva elegida en el formulario. Todo ocurre en una sola transacción.
    /// </summary>
    public async Task<int> RegistrarAsync(SolicitudRetiro solicitud, int idUsuario, CancellationToken ct = default)
    {
        await using var cn = await _conexion.AbrirAsync(ct);
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            await using (var sp = new SqlCommand("sp_RegistrarRetiro", cn, tx) { CommandType = CommandType.StoredProcedure })
            {
                sp.Parameters.Add("@idInscripcion", SqlDbType.Int).Value = solicitud.IdInscripcion;
                sp.Parameters.Add("@tipo", SqlDbType.NVarChar, 20).Value = solicitud.Tipo.ToString();
                sp.Parameters.Add("@motivo", SqlDbType.NVarChar, 300).Value = solicitud.MotivoCompleto;
                sp.Parameters.Add("@institucionDestino", SqlDbType.NVarChar, 150).Value =
                    string.IsNullOrWhiteSpace(solicitud.InstitucionDestino) ? DBNull.Value : solicitud.InstitucionDestino.Trim();
                sp.Parameters.Add("@idUsuario", SqlDbType.Int).Value = idUsuario;
                await sp.ExecuteNonQueryAsync(ct);
            }

            int idRetiro;
            await using (var fecha = new SqlCommand("""
                UPDATE Retiro SET fecha = @fecha WHERE idInscripcion = @idInscripcion;
                SELECT idRetiro FROM Retiro WHERE idInscripcion = @idInscripcion;
                """, cn, tx))
            {
                fecha.Parameters.Add("@fecha", SqlDbType.Date).Value = solicitud.Fecha.Date;
                fecha.Parameters.Add("@idInscripcion", SqlDbType.Int).Value = solicitud.IdInscripcion;
                idRetiro = (int)(await fecha.ExecuteScalarAsync(ct))!;
            }

            await tx.CommitAsync(ct);
            return idRetiro;
        }
        catch
        {
            // Si el procedimiento ya revirtió la transacción, Rollback lanza InvalidOperationException.
            try { await tx.RollbackAsync(CancellationToken.None); } catch (InvalidOperationException) { }
            throw;
        }
    }

    private static async Task<IReadOnlyList<Retiro>> LeerAsync(SqlCommand cmd, CancellationToken ct)
    {
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var lista = new List<Retiro>();
        while (await r.ReadAsync(ct))
        {
            lista.Add(new Retiro
            {
                IdRetiro = r.GetInt32(r.GetOrdinal("idRetiro")),
                Tipo = r.GetString(r.GetOrdinal("tipo")),
                Fecha = r.GetDateTime(r.GetOrdinal("fecha")),
                Motivo = r.GetString(r.GetOrdinal("motivo")),
                InstitucionDestino = r.TextoONulo("institucionDestino"),
                UsuarioRegistro = r.TextoONulo("usuarioRegistro") ?? "—",
                NroConstancia = r.TextoONulo("nroConstancia"),
                CodigoVerificacion = r.TextoONulo("codigoVerificacion"),
                Inscripcion = InscripcionRepository.MapearInscripcion(r),
                IdInscripcion = r.GetInt32(r.GetOrdinal("idInscripcion")),
            });
        }
        return lista;
    }
}
