using System.Globalization;
using Estrella.Application.Consultas;
using Estrella.Application.Gestion;
using Estrella.Application.Recursos;

namespace Estrella.Application.Prestamos;

public sealed record FiltroHistorial(
    string? Q = null, string? Rol = null, string? Estado = null, int? IdRecurso = null,
    DateOnly? Desde = null, DateOnly? Hasta = null, int Pagina = 1, int TamanoPagina = 12)
{
    public RangoCalendario Rango => new(Desde, Hasta);
}

public static class EstadosHistorial
{
    public const string Activo = "Activo";
    public const string Devuelto = "Devuelto";
    public const string Vencido = "Vencido";
    public const string Parcial = "DevueltoParcial";
    public const string Incidencia = "ConIncidencia";

    public static IReadOnlyList<string> Opciones { get; } = [Activo, Devuelto, Vencido, Parcial, Incidencia];
}

public sealed record CabeceraPrestamo
{
    public int IdPrestamo { get; init; }
    public string Codigo => $"PRE-{IdPrestamo:D6}";
    public string? Prestatario { get; init; }
    public string? Rol { get; init; }
    public DateTime FechaPrestamo { get; init; }
    public DateTime FechaDevolucionPrevista { get; init; }
    public DateTime? FechaCierre { get; init; }
    public string? Observaciones { get; init; }
    public required string EstadoRegistrado { get; init; }
    public int UnidadesPrestadas { get; init; }
    public int UnidadesPendientes { get; init; }
    public bool EstaVencido { get; init; }
    public bool TieneIncidencia { get; init; }
    public string Situacion => UnidadesPrestadas == 0 ? ReglasConsulta.SinDato
        : UnidadesPendientes == 0 ? EstadosHistorial.Devuelto
        : EstaVencido ? EstadosHistorial.Vencido
        : UnidadesPendientes < UnidadesPrestadas ? EstadosHistorial.Parcial : EstadosHistorial.Activo;
}

public sealed record FilaHistorial
{
    public required CabeceraPrestamo Prestamo { get; init; }
    public int? IdRecurso { get; init; }
    public string? Recurso { get; init; }
    public string? CodigoRecurso { get; init; }
    public int Cantidad { get; init; }
    public int CantidadProcesada { get; init; }
    public int CantidadRecibida { get; init; }
}

public sealed record IndicadoresHistorial(int Activos, int Devueltos, int Vencidos);
public sealed record ListadoHistorial(Pagina<FilaHistorial> Filas, IndicadoresHistorial Indicadores, IReadOnlyList<string> Roles);

public sealed record EjemplarHistorial(
    int IdDetallePrestamo, int IdEjemplar, int IdRecurso, string CodigoInventario, string Recurso,
    int? IdDevolucion, DateTime? FechaDevolucion, string? Resultado, string? Observaciones);

public sealed record DevolucionHistorial(int IdDevolucion, DateTime FechaDevolucion, string? Observaciones,
    int CantidadProcesada, int CantidadRecibida);

public sealed record RestriccionHistorial(
    int IdRestriccion, int IdDetallePrestamo, string Regla, string Motivo,
    string Tipo, string Estado, DateTime FechaInicio, DateTime? FechaFin);

public sealed record DetalleHistorial(
    CabeceraPrestamo Prestamo,
    IReadOnlyList<FilaHistorial> Recursos,
    IReadOnlyList<EjemplarHistorial> Ejemplares,
    IReadOnlyList<DevolucionHistorial> Devoluciones,
    IReadOnlyList<RestriccionHistorial> Restricciones)
{
    public int CantidadProcesada => Ejemplares.Count(e => e.IdDevolucion != null);
    public int CantidadRecibida => Ejemplares.Count(e => e.IdDevolucion != null && e.Resultado != "Perdido");
}

public interface ILecturaHistorial
{
    Task<ListadoHistorial> ListarAsync(FiltroHistorial filtro, int? idPersona, DateTime ahora, CancellationToken ct);
    Task<DetalleHistorial?> DetalleAsync(int idPrestamo, int? idPersona, DateTime ahora, CancellationToken ct);
}

public sealed class ConsultaHistorial(ILecturaHistorial lectura, RelojEscolar reloj)
{
    public static Dictionary<string, string[]> Validar(FiltroHistorial filtro, bool personal)
    {
        var errores = ReglasConsulta.Validar(filtro.Desde, filtro.Hasta, filtro.Pagina, filtro.TamanoPagina);
        if (filtro.Estado is { Length: > 0 } && !EstadosHistorial.Opciones.Contains(filtro.Estado))
            errores["estado"] = ["Selecciona un estado del historial."];
        if (filtro.Q?.Trim().Length > 150)
            errores["q"] = ["La búsqueda admite hasta 150 caracteres."];
        if (filtro.Rol?.Length > 50)
            errores["rol"] = ["El rol admite hasta 50 caracteres."];
        if (filtro.IdRecurso is <= 0)
            errores["idRecurso"] = ["Usa un identificador de recurso positivo."];
        if (personal && (!string.IsNullOrWhiteSpace(filtro.Q) || !string.IsNullOrWhiteSpace(filtro.Rol) || filtro.IdRecurso != null))
            errores["filtro"] = ["El historial personal admite filtros por estado y fechas."];
        return errores;
    }

    public static int? IdentificarPrestamo(string texto)
    {
        var numero = texto.StartsWith("PRE-", StringComparison.OrdinalIgnoreCase) ? texto.AsSpan(4) : texto.AsSpan();
        return int.TryParse(numero, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;
    }

    public Task<ListadoHistorial> ListarAsync(FiltroHistorial filtro, int? idPersona, CancellationToken ct) =>
        lectura.ListarAsync(filtro with { Q = filtro.Q?.Trim(), Rol = filtro.Rol?.Trim() }, idPersona, reloj.Ahora, ct);

    public Task<DetalleHistorial?> DetalleAsync(int idPrestamo, int? idPersona, CancellationToken ct) =>
        lectura.DetalleAsync(idPrestamo, idPersona, reloj.Ahora, ct);
}
