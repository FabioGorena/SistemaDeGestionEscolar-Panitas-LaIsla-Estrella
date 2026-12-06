namespace SistemaDeGestionEscolar.Datos.Entidades;

public class SolicitudAutorizacion
{
    public int IdSolicitud { get; set; }
    public int IdUsuarioSolicitante { get; set; }
    public int? IdUsuarioAprobador { get; set; }
    public int? IdCalificacion { get; set; }
    public int? IdSesionClase { get; set; }
    public int? IdJustificacion { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public string? ValorPropuesto { get; set; }
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaRespuesta { get; set; }

    public Usuario UsuarioSolicitante { get; set; } = null!;
    public Usuario? UsuarioAprobador { get; set; }
    public Calificacion? Calificacion { get; set; }
    public Justificacion? Justificacion { get; set; }
}
