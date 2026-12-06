using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Data;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Models;
using static SistemaDeGestionEscolar.Modulos.Inscripciones.Data.BaseDatosInscripciones;

namespace SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;

/// <summary>Datos nuevos que envía FormularioModificarInscripcionView.</summary>
public class CambiosInscripcion
{
    public Estudiante Estudiante { get; set; } = new();
    public int IdParalelo { get; set; }
    public Tutor? Tutor { get; set; }
}

/// <summary>
/// CU06 - Modificar Inscripción (Cristhian Bullain).
/// Busca la inscripción, valida los datos nuevos, verifica cupo y horario del paralelo,
/// registra el historial de cambios, genera la constancia de modificación y deja una
/// notificación para el tutor.
/// </summary>
public class ControladorModificarInscripcion(BaseDatosInscripciones bd, OperadorActual operador)
{
    /// <summary>buscarInscripcion(criterio): por CI del estudiante o por número de inscripción.</summary>
    public async Task<List<InscripcionResumen>> BuscarInscripcionAsync(string criterio, CancellationToken ct)
    {
        criterio = criterio.Trim();
        int? numero = int.TryParse(criterio, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;
        await using var cn = await bd.AbrirAsync(ct);
        return await ListaAsync(cn, null, """
            SELECT TOP (50) i.idInscripcion, p.ci, CONCAT(p.nombres, N' ', p.apellidos), g.anio,
                   c.nombre, CONCAT(RTRIM(pa.letra), N' (', t.nombre, N')'), i.estado, i.fechaInscripcion
            FROM Inscripcion i
            JOIN Persona p ON p.idPersona = i.idEstudiante
            JOIN Paralelo pa ON pa.idParalelo = i.idParalelo
            JOIN Curso c ON c.idCurso = pa.idCurso
            JOIN Turno t ON t.idTurno = pa.idTurno
            JOIN GestionAcademica g ON g.idGestion = i.idGestion
            WHERE p.ci = @ci OR i.idInscripcion = @numero
            ORDER BY g.anio DESC, i.fechaInscripcion DESC
            """, r => new InscripcionResumen(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3),
                r.GetString(4), r.GetString(5), r.GetString(6), r.GetDateTime(7)), ct,
            ("@ci", criterio), ("@numero", numero));
    }

    /// <summary>mostrarDatosActuales(): inscripción con estudiante y tutor principal.</summary>
    public async Task<InscripcionActual?> ObtenerInscripcionAsync(int idInscripcion, CancellationToken ct)
    {
        await using var cn = await bd.AbrirAsync(ct);
        return await ObtenerInscripcionAsync(cn, null, idInscripcion, ct);
    }

    private static Task<InscripcionActual?> ObtenerInscripcionAsync(SqlConnection cn, SqlTransaction? tx,
        int idInscripcion, CancellationToken ct) => UnoAsync(cn, tx, """
        SELECT i.idInscripcion, i.idEstudiante, i.idGestion, g.anio, pa.idCurso, c.nombre,
               i.idParalelo, RTRIM(pa.letra) AS letra, t.nombre AS turno, i.estado, i.fechaInscripcion,
               i.pagoInicial, i.documentacionCompleta, p.ci, p.nombres, p.apellidos,
               p.fechaNacimiento, p.telefono, p.direccion,
               tp.idPersona AS idTutor, tp.ci AS tutorCi, tp.nombres AS tutorNombres,
               tp.apellidos AS tutorApellidos, et.parentesco, tp.telefono AS tutorTelefono,
               tp.correo AS tutorCorreo
        FROM Inscripcion i
        JOIN Persona p ON p.idPersona = i.idEstudiante
        JOIN Paralelo pa ON pa.idParalelo = i.idParalelo
        JOIN Curso c ON c.idCurso = pa.idCurso
        JOIN Turno t ON t.idTurno = pa.idTurno
        JOIN GestionAcademica g ON g.idGestion = i.idGestion
        OUTER APPLY (SELECT TOP (1) x.idTutor, x.parentesco FROM EstudianteTutor x
                     WHERE x.idEstudiante = i.idEstudiante
                     ORDER BY x.esContactoPrincipal DESC, x.esTutorLegal DESC, x.idTutor) et
        LEFT JOIN Persona tp ON tp.idPersona = et.idTutor
        WHERE i.idInscripcion = @id
        """, r =>
        {
            Tutor? tutor = r.IsDBNull(r.GetOrdinal("idTutor")) ? null : new Tutor
            {
                IdTutor = r.GetInt32(r.GetOrdinal("idTutor")),
                Ci = Texto(r, "tutorCi"),
                Nombres = r.GetString(r.GetOrdinal("tutorNombres")),
                Apellidos = r.GetString(r.GetOrdinal("tutorApellidos")),
                Parentesco = Texto(r, "parentesco"),
                Telefono = Texto(r, "tutorTelefono"),
                Correo = Texto(r, "tutorCorreo"),
            };
            return new InscripcionActual(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3),
                r.GetInt32(4), r.GetString(5), r.GetInt32(6), r.GetString(7), r.GetString(8), r.GetString(9),
                r.GetDateTime(10), r.GetDecimal(11), r.GetBoolean(12), r.GetString(13), r.GetString(14),
                r.GetString(15), Fecha(r, "fechaNacimiento"), Texto(r, "telefono"), Texto(r, "direccion"), tutor);
        }, ct, ("@id", idInscripcion));

    /// <summary>validarNuevosDatos().</summary>
    public static IEnumerable<string> ValidarNuevosDatos(CambiosInscripcion cambios)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (cambios.Estudiante.FechaNacimiento > hoy)
            yield return "La fecha de nacimiento no puede ser futura.";
        if (cambios.IdParalelo <= 0)
            yield return "Seleccione un paralelo.";
    }

    /// <summary>
    /// verificarHorario(): los bloques horarios del paralelo nuevo deben estar dentro de su turno
    /// y el turno no puede chocar con otra inscripción vigente del estudiante en la misma gestión.
    /// </summary>
    private static async Task VerificarHorarioAsync(SqlConnection cn, SqlTransaction tx,
        InscripcionActual actual, int idParaleloNuevo, CancellationToken ct)
    {
        var fueraDeTurno = await EnteroAsync(cn, tx, """
            SELECT COUNT(*) FROM BloqueHorario b
            JOIN AsignacionDocente a ON a.idAsignacionDocente = b.idAsignacionDocente
            JOIN Paralelo p ON p.idParalelo = a.idParalelo
            JOIN Turno t ON t.idTurno = p.idTurno
            WHERE a.idGestion = @gestion AND a.idParalelo = @paralelo AND a.estado = N'Vigente'
              AND (b.horaInicio < t.horaInicio OR b.horaFin > t.horaFin)
            """, ct, ("@gestion", actual.IdGestion), ("@paralelo", idParaleloNuevo));
        var choques = await EnteroAsync(cn, tx, $"""
            SELECT COUNT(*) FROM Inscripcion i
            JOIN Paralelo op ON op.idParalelo = i.idParalelo
            JOIN Turno ot ON ot.idTurno = op.idTurno
            JOIN Paralelo np ON np.idParalelo = @paralelo
            JOIN Turno nt ON nt.idTurno = np.idTurno
            WHERE i.idEstudiante = @estudiante AND i.idGestion = @gestion
              AND i.idInscripcion <> @inscripcion AND i.estado IN ({InscripcionesRepositorio.EstadosVigentes})
              AND ot.horaInicio < nt.horaFin AND nt.horaInicio < ot.horaFin
            """, ct, ("@paralelo", idParaleloNuevo), ("@estudiante", actual.IdEstudiante),
            ("@gestion", actual.IdGestion), ("@inscripcion", actual.IdInscripcion));
        if (fueraDeTurno > 0 || choques > 0)
            throw new InscripcionException(
                fueraDeTurno > 0
                    ? "El horario del paralelo elegido está fuera de su turno. Elija otro paralelo."
                    : "El turno del paralelo elegido coincide con otra inscripción vigente del estudiante.",
                await InscripcionesRepositorio.SugerirParalelosAsync(cn, tx, actual.IdGestion, actual.IdCurso,
                    idParaleloNuevo, ct));
    }

    /// <summary>
    /// confirmarCambios(): aplica todos los cambios en una transacción; si algo falla no se
    /// guarda nada. Devuelve el id de la ConstanciaModificacion generada.
    /// </summary>
    public async Task<int> ConfirmarCambiosAsync(int idInscripcion, CambiosInscripcion cambios, CancellationToken ct)
    {
        var errores = ValidarNuevosDatos(cambios).ToList();
        if (errores.Count > 0) throw new InscripcionException(string.Join(" ", errores));

        var e = cambios.Estudiante;
        var nuevo = (Ci: e.Ci.Trim(), Nombres: e.Nombres.Trim(), Apellidos: e.Apellidos.Trim(),
            Nacimiento: e.FechaNacimiento, Telefono: Limpiar(e.Telefono), Direccion: Limpiar(e.Direccion));

        await using var cn = await bd.AbrirAsync(ct);
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await InscripcionesRepositorio.VerificarOperadorAsync(cn, tx, operador.IdUsuario, ct);
            // Bloquea la inscripción para que nadie la cambie mientras se guarda.
            await EjecutarAsync(cn, tx,
                "SELECT idInscripcion FROM Inscripcion WITH (UPDLOCK, HOLDLOCK) WHERE idInscripcion = @id",
                ct, ("@id", idInscripcion));
            var actual = await ObtenerInscripcionAsync(cn, tx, idInscripcion, ct)
                ?? throw new InscripcionException("No se encontró la inscripción.");
            if (!actual.EsModificable)
                throw new InscripcionException(
                    $"La inscripción está {actual.Estado}. Solo se modifican inscripciones pendientes o activas.");
            await InscripcionesRepositorio.VerificarGestionAbiertaAsync(cn, tx, actual.IdGestion, ct);

            string? paraleloNuevoTexto = null;
            if (cambios.IdParalelo != actual.IdParalelo)
            {
                var paralelo = await InscripcionesRepositorio.VerificarCupoAsync(cn, tx, actual.IdGestion,
                    actual.IdCurso, cambios.IdParalelo, idInscripcion, ct);
                await VerificarHorarioAsync(cn, tx, actual, cambios.IdParalelo, ct);
                paraleloNuevoTexto = paralelo.Nombre;
            }

            Tutor? tutorNuevo = null;
            if (cambios.Tutor is { IdTutor: > 0 } t)
            {
                if (actual.Tutor is null || actual.Tutor.IdTutor != t.IdTutor)
                    throw new InscripcionException("El tutor indicado no está vinculado a este estudiante.");
                tutorNuevo = new Tutor
                {
                    IdTutor = t.IdTutor, Nombres = t.Nombres.Trim(), Apellidos = t.Apellidos.Trim(),
                    Telefono = Limpiar(t.Telefono), Correo = Limpiar(t.Correo),
                };
            }

            // registrarHistorial(): una fila de Auditoria por campo modificado.
            var modificados = new List<string>();
            async Task Registrar(string entidad, int idRegistro, string campo, string? antes, string? despues)
            {
                if (antes == despues) return;
                modificados.Add(campo);
                await EjecutarAsync(cn, tx, """
                    INSERT INTO Auditoria (idUsuario, accion, entidad, idRegistro, campo, valorAnterior, valorNuevo, motivo)
                    VALUES (@usuario, N'Modificar', @entidad, @registro, @campo, @antes, @despues, @motivo)
                    """, ct, ("@usuario", operador.IdUsuario), ("@entidad", entidad), ("@registro", idRegistro),
                    ("@campo", campo), ("@antes", antes), ("@despues", despues),
                    ("@motivo", $"Inscripcion:{idInscripcion}"));
            }

            var idEst = actual.IdEstudiante;
            await Registrar("Estudiante", idEst, "CI", actual.Ci, nuevo.Ci);
            await Registrar("Estudiante", idEst, "Nombres", actual.Nombres, nuevo.Nombres);
            await Registrar("Estudiante", idEst, "Apellidos", actual.Apellidos, nuevo.Apellidos);
            await Registrar("Estudiante", idEst, "Fecha de nacimiento",
                actual.FechaNacimiento?.ToString("yyyy-MM-dd"), nuevo.Nacimiento?.ToString("yyyy-MM-dd"));
            await Registrar("Estudiante", idEst, "Teléfono", actual.Telefono, nuevo.Telefono);
            await Registrar("Estudiante", idEst, "Dirección", actual.Direccion, nuevo.Direccion);
            if (paraleloNuevoTexto is not null)
                await Registrar("Inscripcion", idInscripcion, "Paralelo",
                    $"{actual.Paralelo} ({actual.Turno})", paraleloNuevoTexto);
            if (tutorNuevo is not null && actual.Tutor is { } ta)
            {
                await Registrar("Tutor", ta.IdTutor, "Nombres del tutor", ta.Nombres, tutorNuevo.Nombres);
                await Registrar("Tutor", ta.IdTutor, "Apellidos del tutor", ta.Apellidos, tutorNuevo.Apellidos);
                await Registrar("Tutor", ta.IdTutor, "Teléfono del tutor", ta.Telefono, tutorNuevo.Telefono);
                await Registrar("Tutor", ta.IdTutor, "Correo del tutor", ta.Correo, tutorNuevo.Correo);
            }
            if (modificados.Count == 0)
                throw new InscripcionException("No hay cambios para guardar.");

            await EjecutarAsync(cn, tx, """
                UPDATE Persona SET ci = @ci, nombres = @nombres, apellidos = @apellidos,
                       fechaNacimiento = @nacimiento, telefono = @telefono, direccion = @direccion
                WHERE idPersona = @id
                """, ct, ("@ci", nuevo.Ci), ("@nombres", nuevo.Nombres), ("@apellidos", nuevo.Apellidos),
                ("@nacimiento", nuevo.Nacimiento?.ToDateTime(TimeOnly.MinValue)), ("@telefono", nuevo.Telefono),
                ("@direccion", nuevo.Direccion), ("@id", idEst));
            if (paraleloNuevoTexto is not null)
                await EjecutarAsync(cn, tx, "UPDATE Inscripcion SET idParalelo = @p WHERE idInscripcion = @id",
                    ct, ("@p", cambios.IdParalelo), ("@id", idInscripcion));
            if (tutorNuevo is not null)
                await EjecutarAsync(cn, tx, """
                    UPDATE Persona SET nombres = @nombres, apellidos = @apellidos, telefono = @telefono, correo = @correo
                    WHERE idPersona = @id
                    """, ct, ("@nombres", tutorNuevo.Nombres), ("@apellidos", tutorNuevo.Apellidos),
                    ("@telefono", tutorNuevo.Telefono), ("@correo", tutorNuevo.Correo), ("@id", tutorNuevo.IdTutor));

            // generarConstancia()
            var resumen = "Campos modificados: " + string.Join(", ", modificados) + ".";
            var idConstancia = await InscripcionesRepositorio.EmitirConstanciaAsync(cn, tx, idInscripcion,
                "Modificacion", resumen, ct);

            // notificarCambio(): queda pendiente en Notificacion para el tutor principal (o el estudiante).
            await EjecutarAsync(cn, tx, """
                INSERT INTO Notificacion (idPersonaDestino, tipo, asunto, mensaje, canal, estado,
                                          entidadReferencia, idReferencia)
                VALUES (@destino, N'ModificacionInscripcion', N'Actualización de inscripción', @mensaje,
                        N'Sistema', N'Pendiente', N'Inscripcion', @id)
                """, ct, ("@destino", actual.Tutor?.IdTutor ?? idEst), ("@id", idInscripcion),
                ("@mensaje", $"La inscripción N° {idInscripcion} de {nuevo.Nombres} {nuevo.Apellidos} fue modificada. {resumen}"));

            await tx.CommitAsync(ct);
            return idConstancia;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw new InscripcionException("El CI ingresado ya pertenece a otra persona registrada.");
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>Historial de modificaciones de una inscripción (HistorialModificacion).</summary>
    public async Task<List<HistorialModificacion>> HistorialAsync(int idInscripcion, CancellationToken ct)
    {
        await using var cn = await bd.AbrirAsync(ct);
        return await ListaAsync(cn, null, """
            SELECT a.fechaHora, COALESCE(p.nombres + N' ' + p.apellidos, u.nombreUsuario), a.entidad,
                   COALESCE(a.campo, CASE a.accion WHEN N'Crear' THEN N'Inscripción registrada' ELSE a.accion END),
                   a.valorAnterior, a.valorNuevo
            FROM Auditoria a
            JOIN Usuario u ON u.idUsuario = a.idUsuario
            LEFT JOIN Persona p ON p.idPersona = u.idPersona
            WHERE a.motivo = CONCAT(N'Inscripcion:', @id)
            ORDER BY a.fechaHora DESC, a.idAuditoria DESC
            """, r => new HistorialModificacion(r.GetDateTime(0), r.GetString(1), r.GetString(2),
                r.GetString(3), r.IsDBNull(4) ? null : r.GetString(4), r.IsDBNull(5) ? null : r.GetString(5)),
            ct, ("@id", idInscripcion));
    }

    /// <summary>Constancias emitidas para una inscripción.</summary>
    public async Task<List<(int Id, string Numero, string Tipo, DateTime Fecha)>> ConstanciasAsync(
        int idInscripcion, CancellationToken ct)
    {
        await using var cn = await bd.AbrirAsync(ct);
        return await ListaAsync(cn, null, """
            SELECT idConstancia, nroConstancia, tipo, fechaEmision FROM Constancia
            WHERE idInscripcion = @id AND tipo IN (N'Inscripcion', N'Modificacion')
            ORDER BY fechaEmision DESC, idConstancia DESC
            """, r => (r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDateTime(3)), ct, ("@id", idInscripcion));
    }
}
