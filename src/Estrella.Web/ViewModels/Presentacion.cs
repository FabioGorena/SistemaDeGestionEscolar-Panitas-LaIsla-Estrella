using System.Globalization;
using Estrella.Application.Alertas;
using Estrella.Application.Consultas;
using Estrella.Application.Prestamos;

namespace Estrella.Web.ViewModels;

public sealed record Cabecera(string Titulo, string Descripcion);
public sealed record BarraSuperior(string Titulo, string? Seccion, string Gestion, int? NotificacionesNoLeidas);
public sealed record PanelEstado(string Titulo, string Descripcion, string Icono = "info", string Variante = "neutral")
{
    public static PanelEstado Pendiente(string descripcion) => new("Implementación pendiente", descripcion, "timelapse", "pending");
    public static PanelEstado Vacio(string titulo, string descripcion) => new(titulo, descripcion, "search");
    public static PanelEstado Error(string titulo, string descripcion) => new(titulo, descripcion, "error", "error");
}

public sealed record EstadoVisual(string Texto, string Icono, string Variante);

public static class SgeUi
{
    public static string FechaFiltro(DateOnly? fecha) => fecha?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
    public static string FechaHora(DateTime? fecha) => fecha?.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) ?? ReglasConsulta.SinDato;
    public static string Dato(string? texto) => string.IsNullOrWhiteSpace(texto) ? ReglasConsulta.SinDato : texto;

    public static Dictionary<string, string> Filtros(params (string Nombre, object? Valor)[] parametros) =>
        parametros.Where(p => p.Valor is not null).ToDictionary(p => p.Nombre, p => p.Valor switch
        {
            DateOnly fecha => FechaFiltro(fecha),
            bool valor => valor ? "true" : "false",
            _ => Convert.ToString(p.Valor, CultureInfo.InvariantCulture) ?? ""
        });

    public static string Etiqueta(string valor) => valor switch
    {
        "MaterialDidactico" => "Material didáctico",
        "EnReparacion" => "En reparación",
        "Danado" => "Dañado",
        "DevueltoParcial" => "Devuelto parcialmente",
        "Dano" => "Daño",
        "Perdida" => "Pérdida",
        EstadosHistorial.Incidencia => "Con incidencia",
        EntregaAlerta.Leida => "Leída",
        TiposAlerta.Devolucion => "Alerta de devolución",
        TiposAlerta.Proxima => "Próxima devolución",
        TiposAlerta.Vencimiento => "Vencimiento",
        TiposAlerta.Restriccion => "Restricción",
        _ => valor
    };

    public static EstadoVisual EstadoRecurso(string valor) => valor switch
    {
        "Disponible" => new("Disponible", "check_circle", "success"),
        "Danado" or "Perdido" or "Baja" => new(Etiqueta(valor), "block", "error"),
        _ => new(Etiqueta(valor), "timelapse", "warning")
    };

    public static EstadoVisual EstadoPrestamo(CabeceraPrestamo prestamo) => prestamo.Situacion switch
    {
        EstadosHistorial.Devuelto => new("Devuelto", "check_circle", "success"),
        EstadosHistorial.Vencido => new("Vencido", "warning", "error"),
        EstadosHistorial.Parcial => new("Devuelto parcialmente", "timelapse", "warning"),
        _ => new(prestamo.Situacion, "info", "neutral")
    };

    public static EstadoVisual EstadoAviso(string estado) => estado switch
    {
        EntregaAlerta.Enviada => new(Etiqueta(estado), "check_circle", "success"),
        EntregaAlerta.Fallida => new(Etiqueta(estado), "error", "error"),
        EntregaAlerta.Pendiente => new(Etiqueta(estado), "timelapse", "warning"),
        _ => new(Etiqueta(estado), "check", "neutral")
    };

    public static EstadoVisual Stock(int disponibles) => disponibles > 0
        ? new("Con existencias", "check_circle", "success")
        : new("Sin existencias", "block", "warning");
}
