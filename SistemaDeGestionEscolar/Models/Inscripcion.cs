namespace SistemaDeGestionEscolar.Models;

/// <summary>
/// Inscripción de un estudiante en un paralelo y gestión.
/// Incluye los datos de curso, paralelo y gestión que muestran las pantallas de CU07 y CU08.
/// </summary>
public class Inscripcion
{
    public int IdInscripcion { get; set; }
    public DateTime FechaInscripcion { get; set; }
    public string Estado { get; set; } = nameof(EstadoInscripcion.Pendiente);
    public decimal PagoInicial { get; set; }
    public bool DocumentacionCompleta { get; set; }
    public string? MotivoAnulacion { get; set; }
    public DateTime? FechaAnulacion { get; set; }

    public Estudiante Estudiante { get; set; } = new();
    public GestionAcademica Gestion { get; set; } = new();

    public int IdParalelo { get; set; }
    public string Curso { get; set; } = "";
    public string Nivel { get; set; } = "";
    public string Paralelo { get; set; } = "";
    public string Turno { get; set; } = "";
    public int CupoMaximo { get; set; }
    public int InscritosParalelo { get; set; }

    /// <summary>Código visible de la inscripción, p. ej. INS-2027-00007.</summary>
    public string Codigo => $"INS-{Gestion.Anio}-{IdInscripcion:D5}";

    public string CursoParalelo => $"{Curso} — \"{Paralelo}\" ({TurnoTexto})";

    public string TurnoTexto => Turno == "Manana" ? "Mañana" : Turno;

    public bool EsVigente => Estado is nameof(EstadoInscripcion.Pendiente) or nameof(EstadoInscripcion.Activa);

    /// <summary>
    /// Regla de CU07: solo se anula una inscripción pendiente o activa y antes del inicio de clases
    /// de su gestión. El procedimiento sp_AnularInscripcion vuelve a validarlo en la base.
    /// </summary>
    public bool ValidarAnulacion(DateTime hoy) => EsVigente && !Gestion.ClasesIniciadas(hoy);

    /// <summary>Regla de CU08: solo se retira a un estudiante con inscripción activa.</summary>
    public bool PermiteRetiro => Estado == nameof(EstadoInscripcion.Activa);
}
