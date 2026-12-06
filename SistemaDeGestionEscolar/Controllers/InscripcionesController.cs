using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Data;
using SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.Controllers;

/// <summary>
/// «control» InscripcionesController — CU07 Anular / cancelar inscripción.
/// Lo usan las vistas IndexInscripcionesView (Pages/Inscripciones/Index) y
/// AnularInscripcionView (Pages/Inscripciones/Anular).
/// </summary>
[NonController]
public class InscripcionesController
{
    public const int LongitudMaximaMotivo = 300;

    private readonly InscripcionRepository _repositorio;
    private readonly UsuarioActual _usuario;
    private readonly TimeProvider _reloj;

    public InscripcionesController(InscripcionRepository repositorio, UsuarioActual usuario, TimeProvider reloj)
    {
        _repositorio = repositorio;
        _usuario = usuario;
        _reloj = reloj;
    }

    public DateTime Hoy => _reloj.GetLocalNow().Date;

    public Task<IReadOnlyList<GestionAcademica>> ListarGestionesAsync(CancellationToken ct = default) =>
        _repositorio.ListarGestionesAsync(ct);

    public Task<IReadOnlyList<Inscripcion>> ListarInscripcionesAsync(int? idGestion, string? estado, string? criterio, CancellationToken ct = default) =>
        _repositorio.ListarAsync(idGestion, estado, criterio, ct);

    public Task<Inscripcion?> BuscarInscripcionAsync(int idInscripcion, CancellationToken ct = default) =>
        _repositorio.ObtenerAsync(idInscripcion, ct);

    public Task<int> ContarPrestamosPendientesAsync(int idEstudiante, CancellationToken ct = default) =>
        _repositorio.ContarPrestamosPendientesAsync(idEstudiante, ct);

    /// <summary>
    /// Paso 6 del escenario principal: verifica que la inscripción esté dentro del periodo permitido.
    /// Devuelve null si se puede anular o el motivo por el que no (extensión 6.a).
    /// </summary>
    public string? ValidarAnulacion(Inscripcion inscripcion)
    {
        if (!inscripcion.EsVigente)
            return $"La inscripción {inscripcion.Codigo} está {inscripcion.Estado.ToLowerInvariant()}: solo se puede anular una inscripción pendiente o activa.";
        if (inscripcion.Gestion.ClasesIniciadas(Hoy))
            return $"No se puede anular: las clases de la gestión {inscripcion.Gestion.Anio} iniciaron el " +
                   $"{inscripcion.Gestion.FechaInicioClases:dd/MM/yyyy}. Para dar de baja al estudiante use Registrar retiro.";
        return null;
    }

    /// <summary>Pasos 8–11: anula la inscripción confirmada y registra el motivo y la auditoría.</summary>
    public async Task<ResultadoOperacion> AnularInscripcionAsync(int idInscripcion, string causal, string? detalle, CancellationToken ct = default)
    {
        var inscripcion = await _repositorio.ObtenerAsync(idInscripcion, ct);
        if (inscripcion is null)
            return ResultadoOperacion.Error("No existe una inscripción que coincida con los datos proporcionados.");

        var noPermitido = ValidarAnulacion(inscripcion);
        if (noPermitido is not null) return ResultadoOperacion.Error(noPermitido);

        var motivo = ComponerMotivo(causal, detalle);
        if (motivo.Length == 0) return ResultadoOperacion.Error("Debe indicar el motivo de la anulación.");
        if (motivo.Length > LongitudMaximaMotivo)
            return ResultadoOperacion.Error($"El motivo y el detalle no pueden superar {LongitudMaximaMotivo} caracteres en total.");

        try
        {
            await _repositorio.AnularAsync(idInscripcion, motivo, _usuario.IdUsuario, ct);
        }
        catch (SqlException ex) when (ex.Number is >= 50001 and <= 50004)
        {
            return ResultadoOperacion.Error(ex.Message);
        }

        return ResultadoOperacion.Ok(
            $"La inscripción {inscripcion.Codigo} de {inscripcion.Estudiante.NombreCompleto} fue anulada correctamente. " +
            $"Se liberó 1 cupo en {inscripcion.Curso} \"{inscripcion.Paralelo}\".", idInscripcion);
    }

    public static string ComponerMotivo(string? causal, string? detalle)
    {
        var c = causal?.Trim() ?? "";
        var d = detalle?.Trim() ?? "";
        if (c.Length == 0) return d;
        return d.Length == 0 ? c : $"{c}: {d}";
    }
}
