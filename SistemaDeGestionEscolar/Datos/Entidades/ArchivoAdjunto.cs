namespace SistemaDeGestionEscolar.Datos.Entidades;

public class ArchivoAdjunto
{
    public int IdArchivo { get; set; }
    public int? IdTarea { get; set; }
    public int? IdJustificacion { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Formato { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }
    public string Ruta { get; set; } = string.Empty;
    public DateTime FechaSubida { get; set; }

    public Tarea? Tarea { get; set; }
    public Justificacion? Justificacion { get; set; }
}
