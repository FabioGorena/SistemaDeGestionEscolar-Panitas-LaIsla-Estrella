using System.ComponentModel.DataAnnotations;
namespace SistemaDeGestionEscolar.Modulos.Malla.Models;
public class Materia
{
    [Key] public int IdMateria { get; set; }
    [Required, MaxLength(100)] public string Nombre { get; set; } = "";
    [MaxLength(300)] public string Descripcion { get; set; } = "";
    public bool Estado { get; set; } = true;
}
public class Curso
{
    [Key] public int IdCurso { get; set; }
    [Required, MaxLength(80)] public string Nombre { get; set; } = "";
    [Required, MaxLength(60)] public string Nivel { get; set; } = "";
}
public class Paralelo
{
    [Key] public int IdParalelo { get; set; }
    [Required, MaxLength(30)] public string Nombre { get; set; } = "";
    [Required, MaxLength(60)] public string Ciclo { get; set; } = "";
}
public class GestionAcademica
{
    [Key] public int IdGestion { get; set; }
    public int Anio { get; set; }
    public bool Estado { get; set; } = true;
}
public class MallaCurricular
{
    [Key] public int IdMalla { get; set; }
    public int IdGestion { get; set; }
    public int IdCurso { get; set; }
    public int IdParalelo { get; set; }
    public bool Estado { get; set; } = true;
    public GestionAcademica Gestion { get; set; } = null!;
    public Curso Curso { get; set; } = null!;
    public Paralelo Paralelo { get; set; } = null!;
    public List<AsignacionMateria> Asignaciones { get; set; } = new();
}
public class AsignacionMateria
{
    [Key] public int IdAsignacion { get; set; }
    public int IdMalla { get; set; }
    public int IdMateria { get; set; }
    public DateTime FechaAsignacion { get; set; }
    public bool Estado { get; set; } = true;
    public MallaCurricular Malla { get; set; } = null!;
    public Materia Materia { get; set; } = null!;
}
