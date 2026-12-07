using System.Globalization;

namespace SistemaDeGestionEscolar.Servicios.Comun;

/// <summary>Formatos de presentación usados por servicios y vistas (independientes de la cultura del servidor).</summary>
public static class Formato
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Nota(decimal nota) => nota.ToString("0.##", Inv);
    public static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", Inv);
    public static string Fecha(DateTime fecha) => fecha.ToString("dd/MM/yyyy", Inv);
    public static string FechaHora(DateTime fecha) => fecha.ToString("dd/MM/yyyy HH:mm", Inv);
    public static string Hora(TimeOnly hora) => hora.ToString("HH:mm", Inv);
    public static string FechaIso(DateOnly fecha) => fecha.ToString("yyyy-MM-dd", Inv);

    public static string EstadoEntrega(string? estado) => estado switch
    {
        "FueraDePlazo" => "Fuera de plazo",
        "NoEntregado" => "No entregado",
        null or "" => "Sin registro",
        _ => estado
    };

    public static readonly string[] Dias = ["", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo"];

    /// <summary>Día de la semana en la convención del esquema (1 = lunes ... 7 = domingo).</summary>
    public static int DiaSemana(DateOnly fecha) => fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

    public static string TipoContenido(string formato) => formato.ToLowerInvariant() switch
    {
        "pdf" => "application/pdf",
        "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "jpg" or "jpeg" => "image/jpeg",
        "png" => "image/png",
        _ => "application/octet-stream"
    };

    public static string Recortar(string? texto, int maximo)
    {
        texto ??= string.Empty;
        return texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";
    }

    /// <summary>
    /// Interpreta una nota escrita por el usuario aceptando punto o coma decimal.
    /// </summary>
    public static bool TryNota(string? texto, out decimal nota)
    {
        nota = 0;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        return decimal.TryParse(texto.Trim().Replace(',', '.'), NumberStyles.Number, Inv, out nota);
    }
}
