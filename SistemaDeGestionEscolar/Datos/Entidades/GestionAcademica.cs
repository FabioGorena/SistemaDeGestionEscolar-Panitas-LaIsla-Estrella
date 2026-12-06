namespace SistemaDeGestionEscolar.Datos.Entidades;

public class GestionAcademica
{
    public int IdGestion { get; set; }
    public int Anio { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaInicioClases { get; set; }
    public DateOnly FechaFin { get; set; }
    public string Estado { get; set; } = string.Empty;
}
