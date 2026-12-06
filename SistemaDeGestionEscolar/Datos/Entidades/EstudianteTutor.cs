namespace SistemaDeGestionEscolar.Datos.Entidades;

public class EstudianteTutor
{
    public int IdEstudiante { get; set; }
    public int IdTutor { get; set; }
    public string Parentesco { get; set; } = string.Empty;
    public bool EsTutorLegal { get; set; }
    public bool EsContactoPrincipal { get; set; }

    public Estudiante Estudiante { get; set; } = null!;
    public Tutor Tutor { get; set; } = null!;
}
