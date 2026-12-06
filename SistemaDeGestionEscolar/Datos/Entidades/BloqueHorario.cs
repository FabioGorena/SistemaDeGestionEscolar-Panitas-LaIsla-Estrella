namespace SistemaDeGestionEscolar.Datos.Entidades;

public class BloqueHorario
{
    public int IdBloque { get; set; }
    public int IdAsignacionDocente { get; set; }
    public int? IdEspacio { get; set; }
    public byte DiaSemana { get; set; }
    public TimeOnly HoraInicio { get; set; }
    public TimeOnly HoraFin { get; set; }

    public AsignacionDocente AsignacionDocente { get; set; } = null!;
    public Espacio? Espacio { get; set; }
}
