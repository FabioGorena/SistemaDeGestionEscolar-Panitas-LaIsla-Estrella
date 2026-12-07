namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Inscripcion
{
    public int IdInscripcion { get; set; }
    public int IdEstudiante { get; set; }
    public int IdParalelo { get; set; }
    public int IdGestion { get; set; }
    public int IdUsuarioRegistro { get; set; }
    public DateTime FechaInscripcion { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal PagoInicial { get; set; }
    public bool DocumentacionCompleta { get; set; }
    public string? MotivoAnulacion { get; set; }
    public DateTime? FechaAnulacion { get; set; }

    public Estudiante Estudiante { get; set; } = null!;
    public Paralelo Paralelo { get; set; } = null!;
    public GestionAcademica Gestion { get; set; } = null!;
}
