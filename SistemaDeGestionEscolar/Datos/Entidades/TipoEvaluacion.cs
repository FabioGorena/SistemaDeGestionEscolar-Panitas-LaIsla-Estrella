namespace SistemaDeGestionEscolar.Datos.Entidades;

public class TipoEvaluacion
{
    public int IdTipoEvaluacion { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal Ponderacion { get; set; }
}
