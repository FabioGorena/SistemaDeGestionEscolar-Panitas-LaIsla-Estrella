namespace SistemaDeGestionEscolar.Datos.Entidades;

public class AsignacionDocente
{
    public int IdAsignacionDocente { get; set; }
    public int IdDocente { get; set; }
    public int IdMateria { get; set; }
    public int IdParalelo { get; set; }
    public int IdGestion { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly? FechaFin { get; set; }
    public string Estado { get; set; } = string.Empty;

    public Docente Docente { get; set; } = null!;
    public Materia Materia { get; set; } = null!;
    public Paralelo Paralelo { get; set; } = null!;
    public GestionAcademica Gestion { get; set; } = null!;
}
