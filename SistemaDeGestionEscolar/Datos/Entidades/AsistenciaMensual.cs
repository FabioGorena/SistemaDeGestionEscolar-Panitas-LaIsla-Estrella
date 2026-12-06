namespace SistemaDeGestionEscolar.Datos.Entidades;

/// <summary>Entidad sin clave mapeada a la vista de la base de datos.</summary>
public class AsistenciaMensual
{
    public int IdInscripcion { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public int FaltasSinJustificar { get; set; }
    public int FaltasJustificadas { get; set; }
    public int AtrasosSinJustificar { get; set; }
    public int AtrasosJustificados { get; set; }
}
