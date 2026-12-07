namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Estudiante
{
    public int IdPersona { get; set; }
    public string CodigoRude { get; set; } = string.Empty;
    public DateOnly FechaIngreso { get; set; }
    public string Estado { get; set; } = string.Empty;

    public Persona Persona { get; set; } = null!;
}
