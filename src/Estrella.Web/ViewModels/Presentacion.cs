namespace Estrella.Web.ViewModels;

public sealed record Cabecera(string Titulo, string Descripcion);
public sealed record BarraSuperior(string Titulo, string? Seccion, string Gestion);
public sealed record PanelEstado(string Titulo, string Descripcion, string Icono = "info", string Variante = "neutral")
{
    public static PanelEstado Pendiente(string descripcion) => new("Implementación pendiente", descripcion, "timelapse", "pending");
    public static PanelEstado Vacio(string titulo, string descripcion) => new(titulo, descripcion, "search");
    public static PanelEstado Error(string titulo, string descripcion) => new(titulo, descripcion, "error", "error");
}

public sealed record EstadoVisual(string Texto, string Icono, string Variante);

public static class SgeUi
{
    public static string Etiqueta(string valor) => valor switch
    {
        "MaterialDidactico" => "Material didáctico",
        "EnReparacion" => "En reparación",
        "Danado" => "Dañado",
        "DevueltoParcial" => "Devuelto parcialmente",
        "Dano" => "Daño",
        "Perdida" => "Pérdida",
        _ => valor
    };

    public static EstadoVisual EstadoRecurso(string valor) => valor switch
    {
        "Disponible" => new("Disponible", "check_circle", "success"),
        "Danado" or "Baja" => new(Etiqueta(valor), "block", "error"),
        _ => new(Etiqueta(valor), "timelapse", "warning")
    };

    public static EstadoVisual Stock(int disponibles) => disponibles > 0
        ? new("Con existencias", "check_circle", "success")
        : new("Sin existencias", "block", "warning");
}
