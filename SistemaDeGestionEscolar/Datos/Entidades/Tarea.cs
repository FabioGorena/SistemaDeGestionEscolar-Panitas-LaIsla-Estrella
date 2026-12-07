namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Tarea
{
    public int IdTarea { get; set; }
    public int IdAsignacionDocente { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public DateTime FechaPublicacion { get; set; }
    public DateTime FechaEntrega { get; set; }
    public bool EsCalificada { get; set; }
    public string Estado { get; set; } = string.Empty;

    public AsignacionDocente AsignacionDocente { get; set; } = null!;
}
