using SistemaDeGestionEscolar.Modulos.Malla.Models;
namespace SistemaDeGestionEscolar.Modulos.Malla.ViewModels;
public class FiltrosMalla
{
    public int IdGestion { get; set; }
    public int IdCurso { get; set; }
    public int IdParalelo { get; set; }
    public bool Completos => IdGestion > 0 && IdCurso > 0 && IdParalelo > 0;
}
public class MallaViewModel : FiltrosMalla
{
    public List<GestionAcademica> Gestiones { get; set; } = new();
    public List<Curso> Cursos { get; set; } = new();
    public List<Paralelo> Paralelos { get; set; } = new();
    public List<Materia> Disponibles { get; set; } = new();
    public List<AsignacionMateria> Asignadas { get; set; } = new();
    public bool FiltrosValidos { get; set; }
    public bool ExisteMalla { get; set; }
    public bool PuedeEditar { get; set; }
    public bool EsConsulta { get; set; }
    public string? Mensaje { get; set; }
}
public class ConfirmacionMalla : FiltrosMalla
{
    public List<int> MateriasIds { get; set; } = new();
    public bool ListaConfirmada { get; set; }
}
