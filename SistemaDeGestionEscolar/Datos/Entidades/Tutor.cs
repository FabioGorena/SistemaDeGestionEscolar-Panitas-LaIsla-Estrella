namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Tutor
{
    public int IdPersona { get; set; }
    public string? Ocupacion { get; set; }
    public string? TelefonoAlternativo { get; set; }

    public Persona Persona { get; set; } = null!;
}
