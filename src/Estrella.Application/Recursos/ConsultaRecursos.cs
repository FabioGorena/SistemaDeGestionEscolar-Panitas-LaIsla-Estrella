namespace Estrella.Application.Recursos;

public sealed record FiltroRecursos(
    string? Q = null,
    string? Tipo = null,
    string? Disponibilidad = null,
    string? Estado = null,
    int Pagina = 1,
    int TamanoPagina = 12);

public static class ValoresRecurso
{
    public static IReadOnlyList<string> Tipos { get; } = Array.AsReadOnly(new[] { "Libro", "MaterialDidactico" });
    public static IReadOnlyList<string> Estados { get; } = Array.AsReadOnly(new[] { "Disponible", "Prestado", "EnReparacion", "Danado", "Baja" });
    public const string ConStock = "ConStock";
    public const string SinStock = "SinStock";
}

public sealed record Pagina<T>(IReadOnlyList<T> Items, int PaginaActual, int TamanoPagina, int Total);

public sealed record RecursoListado(
    int IdRecurso, string Codigo, string Nombre, string Tipo, string Estado,
    string? Ubicacion, string? Autor, string? Materia, string? Descripcion,
    int CantidadTotal, int CantidadDisponible);

public sealed record RecursoDetalle(
    RecursoListado Recurso, DateOnly FechaRegistro, string? Isbn, string? Editorial, int? AnioPublicacion,
    int? IdMateria, string? Formato, string? Nivel, bool TieneLibro, bool TieneMaterial)
{
    public bool TipoCoherente => Recurso.Tipo switch
    {
        "Libro" => TieneLibro && !TieneMaterial,
        "MaterialDidactico" => TieneMaterial && !TieneLibro,
        _ => false
    };
}

public sealed record RecursoDisponibilidad(int IdRecurso, string Estado, int CantidadTotal, int CantidadDisponible);

public interface ILecturaRecursos
{
    Task<Pagina<RecursoListado>> ListarAsync(FiltroRecursos filtro, bool catalogo, CancellationToken ct);
    Task<RecursoDetalle?> ObtenerAsync(int idRecurso, bool catalogo, CancellationToken ct);
    Task<RecursoDisponibilidad?> DisponibilidadAsync(int idRecurso, CancellationToken ct);
}

public sealed class ConsultaRecursos(ILecturaRecursos lectura)
{
    public static Dictionary<string, string[]> Validar(FiltroRecursos filtro, bool catalogo)
    {
        var errores = new Dictionary<string, string[]>();
        if (filtro.Q?.Trim().Length > 150)
            errores["q"] = ["La búsqueda admite hasta 150 caracteres."];
        if (filtro.Tipo is { Length: > 0 } && !ValoresRecurso.Tipos.Contains(filtro.Tipo))
            errores["tipo"] = ["Selecciona Libro o MaterialDidactico."];
        if (filtro.Disponibilidad is { Length: > 0 } and not (ValoresRecurso.ConStock or ValoresRecurso.SinStock))
            errores["disponibilidad"] = ["Selecciona ConStock o SinStock."];
        if (filtro.Estado is { Length: > 0 } && (catalogo || !ValoresRecurso.Estados.Contains(filtro.Estado)))
            errores["estado"] = ["Selecciona un estado válido para esta consulta."];
        if (filtro.TamanoPagina is < 1 or > 50)
            errores["tamanoPagina"] = ["El tamaño de página debe estar entre 1 y 50."];
        if (filtro.Pagina < 1 || (filtro.Pagina - 1L) * filtro.TamanoPagina > int.MaxValue)
            errores["pagina"] = ["El número de página está fuera del rango permitido."];
        return errores;
    }

    public Task<Pagina<RecursoListado>> ListarAsync(FiltroRecursos filtro, bool catalogo, CancellationToken ct) =>
        lectura.ListarAsync(filtro with { Q = filtro.Q?.Trim() }, catalogo, ct);

    public Task<RecursoDetalle?> ObtenerAsync(int idRecurso, bool catalogo, CancellationToken ct) =>
        lectura.ObtenerAsync(idRecurso, catalogo, ct);

    public Task<RecursoDisponibilidad?> DisponibilidadAsync(int idRecurso, CancellationToken ct) =>
        lectura.DisponibilidadAsync(idRecurso, ct);
}
