namespace SistemaDeGestionEscolar.Models;

/// <summary>Estudiante (Persona + Estudiante en SQL Server).</summary>
public class Estudiante
{
    public int IdEstudiante { get; set; }
    public string Ci { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string CodigoRude { get; set; } = "";
    public string Estado { get; set; } = nameof(EstadoEstudiante.Activo);

    public string NombreCompleto => $"{Apellidos}, {Nombres}";

    public string Iniciales =>
        string.Concat(new[] { Apellidos, Nombres }
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => char.ToUpperInvariant(s.Trim()[0])));
}
