namespace SistemaDeGestionEscolar.Datos.Entidades;

public class SesionClase
{
    public int IdSesionClase { get; set; }
    public int IdBloque { get; set; }
    public int IdUsuarioRegistro { get; set; }
    public DateOnly Fecha { get; set; }
    public DateTime HoraRegistro { get; set; }
    public string Estado { get; set; } = string.Empty;

    public BloqueHorario Bloque { get; set; } = null!;
    public Usuario UsuarioRegistro { get; set; } = null!;
}
