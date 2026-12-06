namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Boleta
{
    public int IdBoleta { get; set; }
    public int IdInscripcion { get; set; }
    public int IdPeriodo { get; set; }
    public int IdUsuarioEmite { get; set; }
    public DateTime FechaEmision { get; set; }
    public bool EsCopia { get; set; }
    public decimal? PromedioGeneral { get; set; }
    public List<DetalleBoleta> Detalles { get; set; } = [];
}

public class DetalleBoleta
{
    public int IdDetalleBoleta { get; set; }
    public int IdBoleta { get; set; }
    public int IdMateria { get; set; }
    public decimal NotaFinal { get; set; }
    public string EstadoMateria { get; set; } = string.Empty;
    public int Faltas { get; set; }
    public int Atrasos { get; set; }
}
