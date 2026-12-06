namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Calificacion
{
    public int IdCalificacion { get; set; }
    public int IdInscripcion { get; set; }
    public int IdAsignacionDocente { get; set; }
    public int IdPeriodo { get; set; }
    public int IdTipoEvaluacion { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public decimal Nota { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? Observacion { get; set; }

    public Inscripcion Inscripcion { get; set; } = null!;
    public AsignacionDocente AsignacionDocente { get; set; } = null!;
    public Periodo Periodo { get; set; } = null!;
    public TipoEvaluacion TipoEvaluacion { get; set; } = null!;
}
