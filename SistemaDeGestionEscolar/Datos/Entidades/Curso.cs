namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Curso
{
    public int IdCurso { get; set; }
    public string Nivel { get; set; } = string.Empty;
    public int Grado { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}
