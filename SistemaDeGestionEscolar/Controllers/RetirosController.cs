using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Data;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Controllers;

/// <summary>
/// «control» RetirosController — CU08 Registrar retiro de estudiante.
/// Lo usan las vistas IndexRetirosView (Pages/Retiros/Index) y RegistrarRetiroView (Pages/Retiros/Registrar).
/// </summary>
[NonController]
public class RetirosController
{
    public const int LongitudMaximaMotivo = 300;
    public const int LongitudMaximaInstitucion = 150;

    private readonly RetiroRepository _retiros;
    private readonly InscripcionRepository _inscripciones;
    private readonly UsuarioActual _usuario;
    private readonly TimeProvider _reloj;

    public RetirosController(RetiroRepository retiros, InscripcionRepository inscripciones, UsuarioActual usuario, TimeProvider reloj)
    {
        _retiros = retiros;
        _inscripciones = inscripciones;
        _usuario = usuario;
        _reloj = reloj;
    }

    public DateTime Hoy => _reloj.GetLocalNow().Date;

    public Task<IReadOnlyList<GestionAcademica>> ListarGestionesAsync(CancellationToken ct = default) =>
        _inscripciones.ListarGestionesAsync(ct);

    public Task<IReadOnlyList<Retiro>> ListarRetirosAsync(int? idGestion, string? criterio, string? tipo, string? nivel, CancellationToken ct = default) =>
        _retiros.ListarAsync(idGestion, criterio, tipo, nivel, ct);

    public Task<Retiro?> ObtenerRetiroAsync(int idRetiro, CancellationToken ct = default) =>
        _retiros.ObtenerAsync(idRetiro, ct);

    /// <summary>Paso 3: busca estudiantes por nombre, CI, RUDE o código de inscripción.</summary>
    public Task<IReadOnlyList<Inscripcion>> BuscarEstudianteAsync(int? idGestion, string criterio, CancellationToken ct = default) =>
        _inscripciones.ListarAsync(idGestion, null, criterio, ct);

    public Task<Inscripcion?> ObtenerInscripcionAsync(int idInscripcion, CancellationToken ct = default) =>
        _inscripciones.ObtenerAsync(idInscripcion, ct);

    public Task<IReadOnlyList<Nota>> ConsultarNotasAsync(int idEstudiante, CancellationToken ct = default) =>
        _retiros.ConsultarNotasAsync(idEstudiante, ct);

    public Task<IReadOnlyList<Comportamiento>> ConsultarComportamientoAsync(int idEstudiante, CancellationToken ct = default) =>
        _retiros.ConsultarComportamientoAsync(idEstudiante, ct);

    /// <summary>Resumen académico y conductual que se muestra antes de confirmar el retiro.</summary>
    public async Task<ResumenEstudiante> ResumenAsync(Inscripcion inscripcion, CancellationToken ct = default)
    {
        var notas = await ConsultarNotasAsync(inscripcion.Estudiante.IdEstudiante, ct);
        var comportamiento = await ConsultarComportamientoAsync(inscripcion.Estudiante.IdEstudiante, ct);
        var asistencia = await _retiros.PorcentajeAsistenciaAsync(inscripcion.IdInscripcion, ct);
        var (prestamos, restricciones) = await _retiros.SolvenciaBibliotecaAsync(inscripcion.Estudiante.IdEstudiante, ct);
        return new ResumenEstudiante
        {
            Notas = notas,
            Comportamientos = comportamiento,
            PromedioGeneral = notas.Count == 0 ? null : Math.Round(notas.Average(n => n.Valor), 1),
            PorcentajeAsistencia = asistencia,
            PrestamosPendientes = prestamos,
            RestriccionesVigentes = restricciones,
        };
    }

    /// <summary>Extensión 5.a: el estudiante debe tener una inscripción activa. Devuelve null si se puede retirar.</summary>
    public string? ValidarRetiro(Inscripcion inscripcion)
    {
        if (!inscripcion.PermiteRetiro)
            return $"{inscripcion.Estudiante.NombreCompleto} no posee una inscripción activa " +
                   $"({inscripcion.Codigo} está {inscripcion.Estado.ToLowerInvariant()}). No se puede registrar el retiro.";
        return null;
    }

    /// <summary>Valida los datos del formulario P26. Devuelve los errores por campo.</summary>
    public Dictionary<string, string> ValidarDatos(SolicitudRetiro s, Inscripcion inscripcion)
    {
        var errores = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(s.MotivoPrincipal))
            errores[nameof(s.MotivoPrincipal)] = "Seleccione el motivo principal del retiro.";
        if (s.Tipo == TipoRetiro.Traslado && string.IsNullOrWhiteSpace(s.InstitucionDestino))
            errores[nameof(s.InstitucionDestino)] = "Para un traslado debe indicar la unidad educativa de destino.";
        if ((s.InstitucionDestino?.Trim().Length ?? 0) > LongitudMaximaInstitucion)
            errores[nameof(s.InstitucionDestino)] = $"Máximo {LongitudMaximaInstitucion} caracteres.";
        if (s.MotivoCompleto.Length > LongitudMaximaMotivo)
            errores[nameof(s.Observaciones)] = $"El motivo y las observaciones no pueden superar {LongitudMaximaMotivo} caracteres en total.";
        if (s.Fecha.Date > Hoy)
            errores[nameof(s.Fecha)] = "La fecha efectiva no puede ser posterior a hoy.";
        else if (s.Fecha.Date < inscripcion.Gestion.FechaInicio.Date || s.Fecha.Date > inscripcion.Gestion.FechaFin.Date)
            errores[nameof(s.Fecha)] = $"La fecha debe estar dentro de la gestión {inscripcion.Gestion.Anio} " +
                                       $"({inscripcion.Gestion.FechaInicio:dd/MM/yyyy} – {inscripcion.Gestion.FechaFin:dd/MM/yyyy}).";
        else if (s.Fecha.Date < inscripcion.FechaInscripcion.Date)
            errores[nameof(s.Fecha)] = $"La fecha no puede ser anterior a la inscripción ({inscripcion.FechaInscripcion:dd/MM/yyyy}).";
        return errores;
    }

    /// <summary>
    /// Pasos 10–14: registra el retiro, conserva las notas, elimina el historial de comportamiento y
    /// actualiza el estado del estudiante (actualizarEstadoEstudiante lo realiza sp_RegistrarRetiro).
    /// </summary>
    public async Task<ResultadoOperacion> RegistrarRetiroAsync(SolicitudRetiro solicitud, CancellationToken ct = default)
    {
        var inscripcion = await _inscripciones.ObtenerAsync(solicitud.IdInscripcion, ct);
        if (inscripcion is null)
            return ResultadoOperacion.Error("No existe un estudiante con los datos proporcionados.");
        var noPermitido = ValidarRetiro(inscripcion);
        if (noPermitido is not null) return ResultadoOperacion.Error(noPermitido);
        var errores = ValidarDatos(solicitud, inscripcion);
        if (errores.Count > 0) return ResultadoOperacion.Error(errores.Values.First());

        var comportamientos = (await ConsultarComportamientoAsync(inscripcion.Estudiante.IdEstudiante, ct)).Count;
        try
        {
            var idRetiro = await _retiros.RegistrarAsync(solicitud, _usuario.IdUsuario, ct);
            var tipo = solicitud.Tipo == TipoRetiro.Traslado ? "traslado" : "retiro definitivo";
            return ResultadoOperacion.Ok(
                $"Se registró el {tipo} de {inscripcion.Estudiante.NombreCompleto}. El historial de notas se conservó y " +
                $"se eliminaron {comportamientos} registro(s) de comportamiento.", idRetiro);
        }
        catch (SqlException ex) when (ex.Number is >= 50011 and <= 50013 or 2601 or 2627)
        {
            return ResultadoOperacion.Error(ex.Number is 2601 or 2627
                ? "Esta inscripción ya tiene un retiro registrado."
                : ex.Message);
        }
    }
}
