namespace SistemaDeGestionEscolar.Models;

/// <summary>Tabla GestionAcademica. CU07 usa <see cref="FechaInicioClases"/> como límite para anular.</summary>
public class GestionAcademica
{
    public int IdGestion { get; set; }
    public int Anio { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaInicioClases { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = nameof(EstadoGestion.Planificada);

    /// <summary>Las clases todavía no iniciaron (periodo permitido para anular inscripciones).</summary>
    public bool ClasesIniciadas(DateTime hoy) => hoy.Date >= FechaInicioClases.Date;

    public bool EstaVigente(DateTime hoy) => hoy.Date >= FechaInicio.Date && hoy.Date <= FechaFin.Date;
}
