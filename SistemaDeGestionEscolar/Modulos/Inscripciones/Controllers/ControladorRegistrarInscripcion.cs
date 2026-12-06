using System.Data;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Data;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Models;
using static SistemaDeGestionEscolar.Modulos.Inscripciones.Data.BaseDatosInscripciones;

namespace SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;

/// <summary>Datos de un estudiante ya registrado, para precargar el formulario de CU05.</summary>
public record EstudianteRegistrado(Estudiante Datos, string CodigoRude, string Estado);

/// <summary>
/// CU05 - Registrar Inscripción de Estudiante (Cristhian Bullain).
/// Controlador «control» del diagrama: valida datos, verifica cupo y duplicados,
/// sugiere paralelos alternativos, confirma la inscripción y genera la constancia.
/// </summary>
public class ControladorRegistrarInscripcion(BaseDatosInscripciones bd, OperadorActual operador)
{
    /// <summary>validarDatos(): reglas que no cubren las anotaciones del modelo.</summary>
    public static IEnumerable<string> ValidarDatos(Estudiante estudiante, Inscripcion inscripcion)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (estudiante.FechaNacimiento > hoy)
            yield return "La fecha de nacimiento no puede ser futura.";
        if (estudiante.FechaNacimiento is { } nacimiento && nacimiento < hoy.AddYears(-30))
            yield return "La fecha de nacimiento no corresponde a un estudiante en edad escolar.";
        if (inscripcion.PagoInicial < 0)
            yield return "El pago inicial no puede ser negativo.";
    }

    /// <summary>Busca por CI para reutilizar los datos de un estudiante que ya existe.</summary>
    public async Task<EstudianteRegistrado?> BuscarEstudianteAsync(string ci, CancellationToken ct)
    {
        await using var cn = await bd.AbrirAsync(ct);
        return await UnoAsync(cn, null, """
            SELECT p.ci, p.nombres, p.apellidos, p.fechaNacimiento, p.telefono, p.direccion,
                   e.codigoRude, e.estado
            FROM Persona p JOIN Estudiante e ON e.idPersona = p.idPersona
            WHERE p.ci = @ci
            """, r => new EstudianteRegistrado(new Estudiante
            {
                Ci = r.GetString(0),
                Nombres = r.GetString(1),
                Apellidos = r.GetString(2),
                FechaNacimiento = Fecha(r, "fechaNacimiento"),
                Telefono = Texto(r, "telefono"),
                Direccion = Texto(r, "direccion"),
            }, r.GetString(6), r.GetString(7)), ct, ("@ci", ci.Trim()));
    }

    /// <summary>
    /// confirmarInscripcion(): en una sola transacción verifica operador, gestión, cupo y
    /// duplicado; crea el estudiante si es nuevo, registra la inscripción y emite la constancia.
    /// Devuelve el id de la constancia generada.
    /// </summary>
    public async Task<int> ConfirmarInscripcionAsync(Estudiante estudiante, Inscripcion inscripcion,
        CancellationToken ct)
    {
        var errores = ValidarDatos(estudiante, inscripcion).ToList();
        if (errores.Count > 0) throw new InscripcionException(string.Join(" ", errores));

        var ci = estudiante.Ci.Trim();
        var nombres = estudiante.Nombres.Trim();
        var apellidos = estudiante.Apellidos.Trim();

        await using var cn = await bd.AbrirAsync(ct);
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await InscripcionesRepositorio.VerificarOperadorAsync(cn, tx, operador.IdUsuario, ct);
            await InscripcionesRepositorio.VerificarGestionAbiertaAsync(cn, tx, inscripcion.IdGestion, ct);
            var paralelo = await InscripcionesRepositorio.VerificarCupoAsync(cn, tx, inscripcion.IdGestion,
                inscripcion.IdCurso, inscripcion.IdParalelo, null, ct);

            var existente = await UnoAsync(cn, tx, """
                SELECT p.idPersona, p.nombres, p.apellidos, e.idPersona, e.estado
                FROM Persona p WITH (UPDLOCK, HOLDLOCK)
                LEFT JOIN Estudiante e ON e.idPersona = p.idPersona
                WHERE p.ci = @ci
                """, r => new PersonaExistente(r.GetInt32(0), r.GetString(1), r.GetString(2),
                    !r.IsDBNull(3), r.IsDBNull(4) ? null : r.GetString(4)),
                ct, ("@ci", ci));

            int idEstudiante;
            if (existente is null)
            {
                var rude = Limpiar(inscripcion.CodigoRude)
                    ?? throw new InscripcionException("Para un estudiante nuevo se requiere el código RUDE.");
                idEstudiante = await EnteroAsync(cn, tx, """
                    INSERT INTO Persona (ci, nombres, apellidos, fechaNacimiento, telefono, direccion)
                    OUTPUT INSERTED.idPersona
                    VALUES (@ci, @nombres, @apellidos, @nacimiento, @telefono, @direccion)
                    """, ct, ("@ci", ci), ("@nombres", nombres), ("@apellidos", apellidos),
                    ("@nacimiento", estudiante.FechaNacimiento?.ToDateTime(TimeOnly.MinValue)),
                    ("@telefono", Limpiar(estudiante.Telefono)), ("@direccion", Limpiar(estudiante.Direccion)));
                await EjecutarAsync(cn, tx, """
                    INSERT INTO Estudiante (idPersona, codigoRude, fechaIngreso, estado)
                    VALUES (@id, @rude, CAST(GETDATE() AS date), N'Activo')
                    """, ct, ("@id", idEstudiante), ("@rude", rude));
            }
            else
            {
                if (!existente.EsEstudiante)
                    throw new InscripcionException(
                        "El CI pertenece a una persona registrada que no es estudiante (por ejemplo, un tutor o docente).");
                if (existente.Estado != "Activo")
                    throw new InscripcionException(
                        $"El estudiante con CI {ci} está en estado {existente.Estado} y no puede inscribirse.");
                if (!Iguales(existente.Nombres, nombres) || !Iguales(existente.Apellidos, apellidos))
                    throw new InscripcionException(
                        $"El CI {ci} ya está registrado a nombre de {existente.Nombres} {existente.Apellidos}. " +
                        "Use «Verificar CI» para cargar sus datos o corrija el CI.");
                idEstudiante = existente.Id;
            }

            // verificarDuplicado(): una sola inscripción vigente por estudiante y gestión.
            if (await VerificarDuplicadoAsync(cn, tx, idEstudiante, inscripcion.IdGestion, ct))
                throw new InscripcionException(
                    "El estudiante ya tiene una inscripción vigente en esta gestión. Para cambiarla use «Modificar inscripción».");

            var idInscripcion = await EnteroAsync(cn, tx, """
                INSERT INTO Inscripcion (idEstudiante, idParalelo, idGestion, idUsuarioRegistro,
                                         estado, pagoInicial, documentacionCompleta)
                OUTPUT INSERTED.idInscripcion
                VALUES (@estudiante, @paralelo, @gestion, @usuario, N'Pendiente', @pago, @docs)
                """, ct, ("@estudiante", idEstudiante), ("@paralelo", paralelo.IdParalelo),
                ("@gestion", inscripcion.IdGestion), ("@usuario", operador.IdUsuario),
                ("@pago", inscripcion.PagoInicial), ("@docs", inscripcion.DocumentacionCompleta));

            await EjecutarAsync(cn, tx, """
                INSERT INTO Auditoria (idUsuario, accion, entidad, idRegistro, motivo)
                VALUES (@usuario, N'Crear', N'Inscripcion', @id, @motivo)
                """, ct, ("@usuario", operador.IdUsuario), ("@id", idInscripcion),
                ("@motivo", $"Inscripcion:{idInscripcion}"));

            var idConstancia = await InscripcionesRepositorio.EmitirConstanciaAsync(cn, tx, idInscripcion,
                "Inscripcion", $"Inscripción en {paralelo.Curso} \"{paralelo.Letra}\" turno {paralelo.Turno}.", ct);
            await tx.CommitAsync(ct);
            return idConstancia;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw new InscripcionException("El CI, el código RUDE o la inscripción ya existen en el sistema.");
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static async Task<bool> VerificarDuplicadoAsync(SqlConnection cn, SqlTransaction tx,
        int idEstudiante, int idGestion, CancellationToken ct) =>
        await EnteroAsync(cn, tx, $"""
            SELECT COUNT(*) FROM Inscripcion WITH (UPDLOCK, HOLDLOCK)
            WHERE idEstudiante = @estudiante AND idGestion = @gestion
              AND estado IN ({InscripcionesRepositorio.EstadosVigentes})
            """, ct, ("@estudiante", idEstudiante), ("@gestion", idGestion)) > 0;

    private sealed record PersonaExistente(int Id, string Nombres, string Apellidos, bool EsEstudiante, string? Estado);

    private static bool Iguales(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
