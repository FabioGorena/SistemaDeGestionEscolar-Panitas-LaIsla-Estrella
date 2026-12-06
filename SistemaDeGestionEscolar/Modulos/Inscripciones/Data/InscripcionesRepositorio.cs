using System.Text.Json;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Models;
using static SistemaDeGestionEscolar.Modulos.Inscripciones.Data.BaseDatosInscripciones;

namespace SistemaDeGestionEscolar.Modulos.Inscripciones.Data;

/// <summary>
/// Consultas compartidas por CU05 y CU06: catálogos, cupos, constancias y operador.
/// Las operaciones que escriben reciben la transacción abierta por el controlador.
/// </summary>
public class InscripcionesRepositorio(BaseDatosInscripciones bd)
{
    // Estados de inscripción que ocupan cupo y que pueden modificarse.
    public const string EstadosVigentes = "N'Pendiente', N'Activa'";

    public async Task<List<Opcion>> GestionesAbiertasAsync(CancellationToken ct)
    {
        await using var cn = await bd.AbrirAsync(ct);
        return await ListaAsync(cn, null, """
            SELECT idGestion, CONCAT(anio, N' (', estado, N')') FROM GestionAcademica
            WHERE estado IN (N'Planificada', N'EnCurso') ORDER BY anio
            """, r => new Opcion(r.GetInt32(0), r.GetString(1)), ct);
    }

    public async Task<List<Opcion>> CursosActivosAsync(CancellationToken ct)
    {
        await using var cn = await bd.AbrirAsync(ct);
        return await ListaAsync(cn, null, """
            SELECT idCurso, nombre FROM Curso WHERE activo = 1
            ORDER BY CASE nivel WHEN N'Inicial' THEN 1 WHEN N'Primaria' THEN 2 ELSE 3 END, grado
            """, r => new Opcion(r.GetInt32(0), r.GetString(1)), ct);
    }

    public async Task<List<Paralelo>> ParalelosAsync(int idGestion, int idCurso, CancellationToken ct)
    {
        await using var cn = await bd.AbrirAsync(ct);
        return await ParalelosAsync(cn, null, idGestion, idCurso, ct);
    }

    public static Task<List<Paralelo>> ParalelosAsync(SqlConnection cn, SqlTransaction? tx,
        int idGestion, int idCurso, CancellationToken ct) => ListaAsync(cn, tx, $"""
        SELECT pa.idParalelo, pa.idCurso, c.nombre, RTRIM(pa.letra), t.nombre, pa.cupoMaximo,
               (SELECT COUNT(*) FROM Inscripcion i WHERE i.idGestion = @gestion
                  AND i.idParalelo = pa.idParalelo AND i.estado IN ({EstadosVigentes}))
        FROM Paralelo pa
        JOIN Curso c ON c.idCurso = pa.idCurso
        JOIN Turno t ON t.idTurno = pa.idTurno
        WHERE pa.idCurso = @curso AND pa.activo = 1 AND c.activo = 1
        ORDER BY t.horaInicio, pa.letra
        """, LeerParalelo, ct, ("@gestion", idGestion), ("@curso", idCurso));

    private static Paralelo LeerParalelo(SqlDataReader r) => new(r.GetInt32(0), r.GetInt32(1),
        r.GetString(2), r.GetString(3), r.GetString(4), r.GetInt32(5), r.GetInt32(6));

    /// <summary>
    /// verificarCupo(): bloquea el paralelo y cuenta los inscritos vigentes dentro de la
    /// transacción, para que dos registros simultáneos no superen el cupo máximo.
    /// Si no hay cupo lanza la excepción con los paralelos alternativos del mismo curso.
    /// </summary>
    public static async Task<Paralelo> VerificarCupoAsync(SqlConnection cn, SqlTransaction tx,
        int idGestion, int idCurso, int idParalelo, int? excluirInscripcion, CancellationToken ct)
    {
        var paralelo = await UnoAsync(cn, tx, $"""
            SELECT pa.idParalelo, pa.idCurso, c.nombre, RTRIM(pa.letra), t.nombre, pa.cupoMaximo,
                   (SELECT COUNT(*) FROM Inscripcion i WITH (UPDLOCK, HOLDLOCK)
                     WHERE i.idGestion = @gestion AND i.idParalelo = pa.idParalelo
                       AND i.estado IN ({EstadosVigentes})
                       AND (@excluir IS NULL OR i.idInscripcion <> @excluir))
            FROM Paralelo pa WITH (UPDLOCK, HOLDLOCK)
            JOIN Curso c ON c.idCurso = pa.idCurso
            JOIN Turno t ON t.idTurno = pa.idTurno
            WHERE pa.idParalelo = @paralelo AND pa.idCurso = @curso AND pa.activo = 1 AND c.activo = 1
            """, LeerParalelo, ct, ("@gestion", idGestion), ("@curso", idCurso),
            ("@paralelo", idParalelo), ("@excluir", excluirInscripcion));
        if (paralelo is null)
            throw new InscripcionException("El paralelo no existe, está inactivo o no pertenece al curso seleccionado.");
        if (paralelo.CuposDisponibles <= 0)
        {
            var alternativos = await SugerirParalelosAsync(cn, tx, idGestion, idCurso, idParalelo, ct);
            throw new InscripcionException(alternativos.Count > 0
                    ? $"El paralelo {paralelo.Nombre} no tiene cupos disponibles. Elija uno de los paralelos alternativos."
                    : $"El paralelo {paralelo.Nombre} no tiene cupos disponibles y no hay otro paralelo con cupo en este curso.",
                alternativos);
        }
        return paralelo;
    }

    /// <summary>sugerirParalelos(): paralelos del mismo curso con cupo libre.</summary>
    public static async Task<List<Paralelo>> SugerirParalelosAsync(SqlConnection cn, SqlTransaction? tx,
        int idGestion, int idCurso, int excluirParalelo, CancellationToken ct) =>
        (await ParalelosAsync(cn, tx, idGestion, idCurso, ct))
            .Where(p => p.IdParalelo != excluirParalelo && p.CuposDisponibles > 0).ToList();

    public static async Task VerificarGestionAbiertaAsync(SqlConnection cn, SqlTransaction tx,
        int idGestion, CancellationToken ct)
    {
        var abierta = await EnteroAsync(cn, tx, """
            SELECT COUNT(*) FROM GestionAcademica
            WHERE idGestion = @id AND estado IN (N'Planificada', N'EnCurso')
            """, ct, ("@id", idGestion));
        if (abierta == 0)
            throw new InscripcionException("La gestión académica no existe o ya está cerrada.");
    }

    /// <summary>
    /// El actor de CU05/CU06 es el Personal Administrativo; la Directora (Directivo) también
    /// puede operar porque supervisa el proceso de inscripción.
    /// </summary>
    public static async Task VerificarOperadorAsync(SqlConnection cn, SqlTransaction? tx,
        int idUsuario, CancellationToken ct)
    {
        var valido = await EnteroAsync(cn, tx, """
            SELECT COUNT(*) FROM Usuario u JOIN Personal p ON p.idPersona = u.idPersona
            WHERE u.idUsuario = @usuario AND u.estado = N'Activo' AND p.estado = N'Activo'
              AND p.tipoPersonal IN (N'Administrativo', N'Directivo')
            """, ct, ("@usuario", idUsuario));
        if (valido == 0)
            throw new InscripcionException(
                "El usuario de la sesión no es personal administrativo activo. Revise Sesion:IdUsuario en appsettings.json.");
    }

    private sealed record DatosConstancia(string Ci, string Nombres, string Apellidos, string Curso,
        string Paralelo, string Turno, int Gestion, string Detalle);

    /// <summary>
    /// generarConstancia(): guarda una copia de los datos en Constancia.detalle para que una
    /// modificación posterior no cambie lo que dice una constancia ya emitida.
    /// </summary>
    public static async Task<int> EmitirConstanciaAsync(SqlConnection cn, SqlTransaction tx,
        int idInscripcion, string tipo, string detalle, CancellationToken ct)
    {
        var datos = await UnoAsync(cn, tx, """
            SELECT p.ci, p.nombres, p.apellidos, c.nombre, RTRIM(pa.letra), t.nombre, g.anio
            FROM Inscripcion i
            JOIN Persona p ON p.idPersona = i.idEstudiante
            JOIN Paralelo pa ON pa.idParalelo = i.idParalelo
            JOIN Curso c ON c.idCurso = pa.idCurso
            JOIN Turno t ON t.idTurno = pa.idTurno
            JOIN GestionAcademica g ON g.idGestion = i.idGestion
            WHERE i.idInscripcion = @id
            """, r => new DatosConstancia(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.GetString(4), r.GetString(5), r.GetInt32(6), detalle), ct, ("@id", idInscripcion))
            ?? throw new InscripcionException("No se encontró la inscripción para emitir la constancia.");

        var json = "v1:" + JsonSerializer.Serialize(datos);
        if (json.Length > 500)
        {
            datos = datos with { Detalle = detalle[..Math.Max(0, detalle.Length - (json.Length - 500) - 3)] + "..." };
            json = "v1:" + JsonSerializer.Serialize(datos);
        }

        var prefijo = tipo == "Inscripcion" ? "INS" : "MOD";
        var numero = $"{prefijo}-{DateTime.Now:yyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        return await EnteroAsync(cn, tx, """
            INSERT INTO Constancia (idInscripcion, nroConstancia, tipo, codigoVerificacion, detalle)
            OUTPUT INSERTED.idConstancia
            VALUES (@inscripcion, @numero, @tipo, @codigo, @detalle)
            """, ct, ("@inscripcion", idInscripcion), ("@numero", numero), ("@tipo", tipo),
            ("@codigo", Guid.NewGuid().ToString("N")), ("@detalle", json));
    }

    public async Task<Constancia?> ObtenerConstanciaAsync(int idConstancia, CancellationToken ct)
    {
        await using var cn = await bd.AbrirAsync(ct);
        return await UnoAsync(cn, null, """
            SELECT co.idConstancia, co.nroConstancia, co.tipo, co.fechaEmision, co.codigoVerificacion,
                   i.idInscripcion, p.ci, p.nombres, p.apellidos, c.nombre, RTRIM(pa.letra), t.nombre,
                   g.anio, co.detalle
            FROM Constancia co
            JOIN Inscripcion i ON i.idInscripcion = co.idInscripcion
            JOIN Persona p ON p.idPersona = i.idEstudiante
            JOIN Paralelo pa ON pa.idParalelo = i.idParalelo
            JOIN Curso c ON c.idCurso = pa.idCurso
            JOIN Turno t ON t.idTurno = pa.idTurno
            JOIN GestionAcademica g ON g.idGestion = i.idGestion
            WHERE co.idConstancia = @id AND co.tipo IN (N'Inscripcion', N'Modificacion')
            """, r =>
            {
                var detalle = r.IsDBNull(13) ? null : r.GetString(13);
                DatosConstancia? copia = null;
                if (detalle?.StartsWith("v1:", StringComparison.Ordinal) == true)
                {
                    try { copia = JsonSerializer.Deserialize<DatosConstancia>(detalle[3..]); }
                    catch (JsonException) { copia = null; }
                }
                return new Constancia(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDateTime(3),
                    r.GetString(4), r.GetInt32(5), copia?.Ci ?? r.GetString(6),
                    copia?.Nombres ?? r.GetString(7), copia?.Apellidos ?? r.GetString(8),
                    copia?.Curso ?? r.GetString(9), copia?.Paralelo ?? r.GetString(10),
                    copia?.Turno ?? r.GetString(11), copia?.Gestion ?? r.GetInt32(12),
                    copia?.Detalle ?? detalle);
            }, ct, ("@id", idConstancia));
    }
}
