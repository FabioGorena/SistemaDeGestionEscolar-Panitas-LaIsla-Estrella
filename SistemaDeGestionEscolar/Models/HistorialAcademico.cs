namespace SistemaDeGestionEscolar.Models;

/// <summary>Nota publicada de una materia en un periodo (se conserva al retirar al estudiante).</summary>
public class Nota
{
    public string Materia { get; set; } = "";
    public string Periodo { get; set; } = "";
    public decimal Valor { get; set; }
    public int CantidadNotas { get; set; }
}

/// <summary>Registro del historial de comportamiento (se elimina al retirar al estudiante).</summary>
public class Comportamiento
{
    public int IdComportamiento { get; set; }
    public DateTime Fecha { get; set; }
    public string Descripcion { get; set; } = "";
}

/// <summary>Resumen académico y conductual de la pantalla P26.</summary>
public class ResumenEstudiante
{
    public IReadOnlyList<Nota> Notas { get; set; } = [];
    public IReadOnlyList<Comportamiento> Comportamientos { get; set; } = [];
    public decimal? PromedioGeneral { get; set; }
    public decimal? PorcentajeAsistencia { get; set; }
    public int PrestamosPendientes { get; set; }
    public int RestriccionesVigentes { get; set; }

    public bool SolventeBiblioteca => PrestamosPendientes == 0 && RestriccionesVigentes == 0;
}

/// <summary>Resultado de una operación de CU07/CU08 para mostrar en pantalla.</summary>
public record ResultadoOperacion(bool Exito, string Mensaje, int? IdGenerado = null)
{
    public static ResultadoOperacion Ok(string mensaje, int? id = null) => new(true, mensaje, id);
    public static ResultadoOperacion Error(string mensaje) => new(false, mensaje);
}
