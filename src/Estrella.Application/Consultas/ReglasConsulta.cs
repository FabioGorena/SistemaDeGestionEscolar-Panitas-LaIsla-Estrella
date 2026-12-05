namespace Estrella.Application.Consultas;

public readonly record struct RangoCalendario(DateOnly? Desde, DateOnly? Hasta)
{
    public DateTime? Inicio => Desde?.ToDateTime(TimeOnly.MinValue);
    public DateTime? FinExclusivo => Hasta is null || Hasta == DateOnly.MaxValue
        ? null
        : Hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
}

public static class ReglasConsulta
{
    public static Dictionary<string, string[]> Validar(DateOnly? desde, DateOnly? hasta, int pagina, int tamanoPagina)
    {
        var errores = new Dictionary<string, string[]>();
        if (desde > hasta)
            errores["hasta"] = ["La fecha final debe ser igual o posterior a la inicial."];
        if (tamanoPagina is < 1 or > 50)
            errores["tamanoPagina"] = ["El tamaño de página debe estar entre 1 y 50."];
        if (pagina < 1 || (pagina - 1L) * tamanoPagina > int.MaxValue)
            errores["pagina"] = ["El número de página está fuera del rango permitido."];
        return errores;
    }

    public const string SinDato = "Sin dato";
}
