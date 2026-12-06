namespace SistemaDeGestionEscolar.Datos.Entidades;

public class Paralelo
{
    public int IdParalelo { get; set; }
    public int IdCurso { get; set; }
    public int IdTurno { get; set; }
    public string Letra { get; set; } = string.Empty;
    public int CupoMaximo { get; set; }
    public bool Activo { get; set; }

    public Curso Curso { get; set; } = null!;
    public Turno Turno { get; set; } = null!;
}
