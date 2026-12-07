namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Docente
{
    public int IdPersona { get; set; }
    public string? Especialidad { get; set; }

    public Persona Persona { get; set; } = null!;
}
