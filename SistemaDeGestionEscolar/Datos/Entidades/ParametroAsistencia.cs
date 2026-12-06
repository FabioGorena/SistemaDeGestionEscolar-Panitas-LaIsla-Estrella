namespace SistemaDeGestionEscolar.Datos.Entidades;

public class ParametroAsistencia
{
    public int IdParametro { get; set; }
    public int IdGestion { get; set; }
    public int MaxFaltasMes { get; set; }
    public int MaxAtrasosMes { get; set; }
    public int ToleranciaMinutos { get; set; }
    public int DiasPlazoJustificacion { get; set; }
}
