using Estrella.Application.Recursos;

namespace Estrella.Web.ViewModels;

public sealed record PaginacionConsulta(int PaginaActual, int TamanoPagina, int Total, string Destino,
    Dictionary<string, string> Filtros, string? Fragmento = null)
{
    public long Paginas => Math.Max(1L, (Total + TamanoPagina - 1L) / TamanoPagina);
    public static PaginacionConsulta Para<T>(Pagina<T> pagina, string destino, Dictionary<string, string> filtros,
        string? fragmento = null) =>
        new(pagina.PaginaActual, pagina.TamanoPagina, pagina.Total, destino, filtros, fragmento);
}
