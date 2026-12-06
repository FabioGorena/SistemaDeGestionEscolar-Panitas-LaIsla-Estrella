namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Periodo
{
    public int IdPeriodo { get; set; }
    public int IdGestion { get; set; }
    public int Numero { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public string Estado { get; set; } = string.Empty;
}
