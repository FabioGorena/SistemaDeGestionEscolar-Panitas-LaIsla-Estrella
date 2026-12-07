namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Turno
{
    public int IdTurno { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public TimeOnly HoraInicio { get; set; }
    public TimeOnly HoraFin { get; set; }
}
