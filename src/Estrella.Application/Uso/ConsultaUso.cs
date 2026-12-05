using Estrella.Application.Consultas;
using Estrella.Application.Gestion;
using Estrella.Application.Recursos;

namespace Estrella.Application.Uso;

public sealed record FiltroUso(DateOnly? Desde = null, DateOnly? Hasta = null, int? UmbralStock = null,
    int Pagina = 1, int TamanoPagina = 12);

public sealed record OpcionesUso(int UmbralStock = 2);

public sealed record IndicadoresUso(int PrestamosDistintos, int PrestamosPorRecurso, long UnidadesPrestadas);
public sealed record RecursoUso(int IdRecurso, string Codigo, string Nombre, string Tipo, int Prestamos, long Unidades);
public sealed record DistribucionUso(string Categoria, int PrestamosPorRecurso, long UnidadesPrestadas);
public sealed record StockReducido(int IdRecurso, string Codigo, string Nombre, int CantidadDisponible, int CantidadTotal);
public sealed record UsoMensual(int Anio, int Mes, int Prestamos, long Unidades);
public sealed record UsoReciente(int IdPrestamo, string? Prestatario, string? RolActual, string? Curso,
    DateTime FechaPrestamo, int Cantidad);

public sealed record ResumenUso(RangoCalendario Periodo, int UmbralStock, IndicadoresUso Indicadores,
    IReadOnlyList<RecursoUso> MayorUso, IReadOnlyList<RecursoUso> MenorUso,
    IReadOnlyList<DistribucionUso> PorTipo, IReadOnlyList<DistribucionUso> PorRolActual,
    Pagina<StockReducido> BajoStock);

public sealed record ActividadRecurso(IndicadoresUso Indicadores, IReadOnlyList<UsoMensual> Meses, Pagina<UsoReciente> Recientes);
public sealed record DetalleUso(RecursoDetalle Ficha, RangoCalendario Periodo, ActividadRecurso Actividad);

public interface ILecturaUso
{
    Task<ResumenUso> ResumenAsync(RangoCalendario periodo, int umbral, int pagina, int tamano, CancellationToken ct);
    Task<ActividadRecurso> ActividadAsync(int idRecurso, RangoCalendario periodo, int pagina, int tamano, CancellationToken ct);
}

public sealed class ConsultaUso(ILecturaUso lectura, ConsultaRecursos recursos, RelojEscolar reloj, OpcionesUso opciones)
{
    public static Dictionary<string, string[]> Validar(FiltroUso filtro)
    {
        var errores = ReglasConsulta.Validar(filtro.Desde, filtro.Hasta, filtro.Pagina, filtro.TamanoPagina);
        if (filtro.UmbralStock is < 0)
            errores["umbralStock"] = ["El umbral debe ser un entero no negativo."];
        return errores;
    }

    public RangoCalendario Periodo(FiltroUso filtro)
    {
        var ahora = reloj.Ahora;
        var desde = filtro.Desde ?? new DateOnly(filtro.Hasta?.Year ?? ahora.Year, 1, 1);
        var hasta = filtro.Hasta ?? (filtro.Desde.HasValue ? new DateOnly(desde.Year, 12, 31) : DateOnly.FromDateTime(ahora));
        return new(desde, hasta);
    }

    public Task<ResumenUso> ResumenAsync(FiltroUso filtro, CancellationToken ct) =>
        lectura.ResumenAsync(Periodo(filtro), filtro.UmbralStock ?? opciones.UmbralStock, filtro.Pagina, filtro.TamanoPagina, ct);

    public async Task<DetalleUso?> DetalleAsync(int idRecurso, FiltroUso filtro, CancellationToken ct)
    {
        var ficha = await recursos.ObtenerAsync(idRecurso, false, ct);
        if (ficha is null)
            return null;

        var periodo = Periodo(filtro);
        var actividad = await lectura.ActividadAsync(idRecurso, periodo, filtro.Pagina, filtro.TamanoPagina, ct);
        var porMes = actividad.Meses.ToDictionary(mes => (mes.Anio, mes.Mes));
        var desde = periodo.Desde!.Value;
        var hasta = periodo.Hasta!.Value;
        var primero = desde.Year * 12 + desde.Month - 1;
        var ultimo = hasta.Year * 12 + hasta.Month - 1;
        var meses = Enumerable.Range(primero, ultimo - primero + 1)
            .Select(indice => porMes.GetValueOrDefault((indice / 12, indice % 12 + 1))
                ?? new UsoMensual(indice / 12, indice % 12 + 1, 0, 0))
            .ToArray();

        return new DetalleUso(ficha, periodo, actividad with { Meses = meses });
    }
}
