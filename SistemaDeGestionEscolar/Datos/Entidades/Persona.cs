namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Persona
{
    public int IdPersona { get; set; }
    public string Ci { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public DateOnly? FechaNacimiento { get; set; }
    public string? Sexo { get; set; }
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public string? Direccion { get; set; }
    public DateTime FechaRegistro { get; set; }
    public bool Activo { get; set; }

    public string NombreCompleto => $"{Nombres} {Apellidos}";
    public string ApellidosNombres => $"{Apellidos}, {Nombres}";
}
