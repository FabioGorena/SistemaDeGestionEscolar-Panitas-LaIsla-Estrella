namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Materia
{
    public int IdMateria { get; set; }
    public int? IdAreaAcademica { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int CargaHorariaSemanal { get; set; }
    public bool Activo { get; set; }
}
