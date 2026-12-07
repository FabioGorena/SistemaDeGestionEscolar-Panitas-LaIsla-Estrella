namespace SistemaDeGestionEscolar.Datos.Entidades;

public class EntregaTarea
{
    public int IdEntrega { get; set; }
    public int IdTarea { get; set; }
    public int IdInscripcion { get; set; }
    public int? IdCalificacion { get; set; }
    public string EstadoEntrega { get; set; } = string.Empty;
    public DateTime? FechaEntrega { get; set; }
    public string? Observacion { get; set; }

    public Tarea Tarea { get; set; } = null!;
    public Inscripcion Inscripcion { get; set; } = null!;
    public Calificacion? Calificacion { get; set; }
}
