namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Justificacion
{
    public int IdJustificacion { get; set; }
    public int IdAsistencia { get; set; }
    public int? IdTutorPresenta { get; set; }
    public int? IdUsuarioValida { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public DateOnly FechaPresentacion { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string Estado { get; set; } = string.Empty;

    public AsistenciaEstudiante Asistencia { get; set; } = null!;
}
