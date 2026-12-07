namespace SistemaDeGestionEscolar.Datos.Entidades;

/// <summary>Entidad sin clave mapeada a la vista de la base de datos.</summary>
public class PromedioMateriaPeriodo
{
    public int IdInscripcion { get; set; }
    public int IdMateria { get; set; }
    public int IdPeriodo { get; set; }
    public decimal? Promedio { get; set; }
    public int CantidadNotas { get; set; }
}
