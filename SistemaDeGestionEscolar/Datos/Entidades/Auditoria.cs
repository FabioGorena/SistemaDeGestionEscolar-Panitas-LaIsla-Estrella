namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Auditoria
{
    public long IdAuditoria { get; set; }
    public int IdUsuario { get; set; }
    public DateTime FechaHora { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public int IdRegistro { get; set; }
    public string? Campo { get; set; }
    public string? ValorAnterior { get; set; }
    public string? ValorNuevo { get; set; }
    public string? Motivo { get; set; }

    public Usuario Usuario { get; set; } = null!;
}
