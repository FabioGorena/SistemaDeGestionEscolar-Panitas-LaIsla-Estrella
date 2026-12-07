namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Notificacion
{
    public int IdNotificacion { get; set; }
    public int? IdPersonaDestino { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Asunto { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string Canal { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaEnvio { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int Intentos { get; set; }
    public string? EntidadReferencia { get; set; }
    public int? IdReferencia { get; set; }
}
