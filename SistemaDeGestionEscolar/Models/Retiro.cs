namespace SistemaDeGestionEscolar.Models;

/// <summary>Retiro definitivo o traslado de un estudiante (CU08).</summary>
public class Retiro
{
    public int IdRetiro { get; set; }
    public int IdInscripcion { get; set; }
    public string Tipo { get; set; } = nameof(TipoRetiro.Retiro);
    public DateTime Fecha { get; set; }
    public string Motivo { get; set; } = "";
    public string? InstitucionDestino { get; set; }
    public string UsuarioRegistro { get; set; } = "";

    public Inscripcion Inscripcion { get; set; } = new();
    public string? NroConstancia { get; set; }
    public string? CodigoVerificacion { get; set; }

    public bool EsTraslado => Tipo == nameof(TipoRetiro.Traslado);
    public string TipoTexto => EsTraslado ? "Traslado" : "Retiro definitivo";
}

/// <summary>Datos que la directora ingresa en el formulario de retiro.</summary>
public class SolicitudRetiro
{
    public int IdInscripcion { get; set; }
    public TipoRetiro Tipo { get; set; }
    public DateTime Fecha { get; set; }
    public string MotivoPrincipal { get; set; } = "";
    public string? InstitucionDestino { get; set; }
    public string? Observaciones { get; set; }

    /// <summary>Texto guardado en Retiro.motivo (máximo 300 caracteres en SQL Server).</summary>
    public string MotivoCompleto =>
        string.IsNullOrWhiteSpace(Observaciones)
            ? MotivoPrincipal.Trim()
            : $"{MotivoPrincipal.Trim()}. {Observaciones.Trim()}";
}
