namespace SistemaDeGestionEscolar.Datos.Entidades;

public class AsistenciaEstudiante
{
    public int IdAsistencia { get; set; }
    public int IdSesionClase { get; set; }
    public int IdInscripcion { get; set; }
    public string Estado { get; set; } = string.Empty;
    public TimeOnly? HoraLlegada { get; set; }
    public bool Justificado { get; set; }

    public SesionClase SesionClase { get; set; } = null!;
    public Inscripcion Inscripcion { get; set; } = null!;
}
