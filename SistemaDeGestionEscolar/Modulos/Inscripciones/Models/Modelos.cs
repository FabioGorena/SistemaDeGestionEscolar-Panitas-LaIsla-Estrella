using System.ComponentModel.DataAnnotations;

namespace SistemaDeGestionEscolar.Modulos.Inscripciones.Models;

// Modelos de CU05 (Registrar Inscripción) y CU06 (Modificar Inscripción) - Cristhian Bullain.
// Los nombres siguen el diagrama de clases del análisis de requerimientos y se mapean
// al esquema compartido GestionEscolar3Grupos (Persona, Estudiante, Inscripcion, ...).

/// <summary>Datos del estudiante que captura FormularioRegistrarInscripcionView.</summary>
public class Estudiante
{
    [Required(ErrorMessage = "El CI es obligatorio.")]
    [StringLength(20, ErrorMessage = "El CI admite como máximo 20 caracteres.")]
    [RegularExpression(@"^[0-9A-Za-z\-]+$", ErrorMessage = "El CI solo admite letras, números y guiones.")]
    [Display(Name = "CI")]
    public string Ci { get; set; } = "";

    [Required(ErrorMessage = "Los nombres son obligatorios.")]
    [StringLength(80, ErrorMessage = "Los nombres admiten como máximo 80 caracteres.")]
    public string Nombres { get; set; } = "";

    [Required(ErrorMessage = "Los apellidos son obligatorios.")]
    [StringLength(80, ErrorMessage = "Los apellidos admiten como máximo 80 caracteres.")]
    public string Apellidos { get; set; } = "";

    [DataType(DataType.Date)]
    [Display(Name = "Fecha de nacimiento")]
    public DateOnly? FechaNacimiento { get; set; }

    [StringLength(20, ErrorMessage = "El teléfono admite como máximo 20 caracteres.")]
    [Phone(ErrorMessage = "El teléfono no es válido.")]
    [Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [StringLength(200, ErrorMessage = "La dirección admite como máximo 200 caracteres.")]
    [Display(Name = "Dirección")]
    public string? Direccion { get; set; }
}

/// <summary>Datos de la inscripción nueva (CU05).</summary>
public class Inscripcion
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione la gestión.")]
    [Display(Name = "Gestión")]
    public int IdGestion { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el curso.")]
    [Display(Name = "Curso")]
    public int IdCurso { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el paralelo.")]
    [Display(Name = "Paralelo")]
    public int IdParalelo { get; set; }

    [StringLength(20, ErrorMessage = "El código RUDE admite como máximo 20 caracteres.")]
    [Display(Name = "Código RUDE")]
    public string? CodigoRude { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "El pago inicial no puede ser negativo.")]
    [Display(Name = "Pago inicial (Bs)")]
    public decimal PagoInicial { get; set; }

    [Display(Name = "Documentación completa")]
    public bool DocumentacionCompleta { get; set; }
}

/// <summary>Datos editables del tutor principal (CU06).</summary>
public class Tutor
{
    public int IdTutor { get; set; }

    [StringLength(20)]
    public string? Ci { get; set; }

    [Required(ErrorMessage = "Los nombres del tutor son obligatorios.")]
    [StringLength(80, ErrorMessage = "Los nombres del tutor admiten como máximo 80 caracteres.")]
    [Display(Name = "Nombres del tutor")]
    public string Nombres { get; set; } = "";

    [Required(ErrorMessage = "Los apellidos del tutor son obligatorios.")]
    [StringLength(80, ErrorMessage = "Los apellidos del tutor admiten como máximo 80 caracteres.")]
    [Display(Name = "Apellidos del tutor")]
    public string Apellidos { get; set; } = "";

    public string? Parentesco { get; set; }

    [StringLength(20, ErrorMessage = "El teléfono del tutor admite como máximo 20 caracteres.")]
    [Phone(ErrorMessage = "El teléfono del tutor no es válido.")]
    [Display(Name = "Teléfono del tutor")]
    public string? Telefono { get; set; }

    [StringLength(120, ErrorMessage = "El correo del tutor admite como máximo 120 caracteres.")]
    [EmailAddress(ErrorMessage = "El correo del tutor no es válido.")]
    [Display(Name = "Correo del tutor")]
    public string? Correo { get; set; }
}

public record Opcion(int Id, string Texto);

/// <summary>Paralelo con su cupo calculado para una gestión.</summary>
public record Paralelo(int IdParalelo, int IdCurso, string Curso, string Letra, string Turno,
    int CupoMaximo, int Ocupados)
{
    public int CuposDisponibles => Math.Max(0, CupoMaximo - Ocupados);
    public string Nombre => $"{Letra} ({Turno})";
}

/// <summary>Inscripción existente con los datos que muestra FormularioModificarInscripcionView.</summary>
public record InscripcionActual(int IdInscripcion, int IdEstudiante, int IdGestion, int Gestion,
    int IdCurso, string Curso, int IdParalelo, string Paralelo, string Turno, string Estado,
    DateTime FechaInscripcion, decimal PagoInicial, bool DocumentacionCompleta,
    string Ci, string Nombres, string Apellidos, DateOnly? FechaNacimiento,
    string? Telefono, string? Direccion, Tutor? Tutor)
{
    public bool EsModificable => Estado is "Pendiente" or "Activa";
}

/// <summary>Fila del resultado de búsqueda (FormularioBuscarInscripcionView).</summary>
public record InscripcionResumen(int IdInscripcion, string Ci, string Estudiante, int Gestion,
    string Curso, string Paralelo, string Estado, DateTime FechaInscripcion)
{
    public bool EsModificable => Estado is "Pendiente" or "Activa";
}

/// <summary>ConstanciaInscripcion / ConstanciaModificacion del diagrama.</summary>
public record Constancia(int IdConstancia, string NroConstancia, string Tipo, DateTime FechaEmision,
    string CodigoVerificacion, int IdInscripcion, string Ci, string Nombres, string Apellidos,
    string Curso, string Paralelo, string Turno, int Gestion, string? Detalle)
{
    public string DatosEstudiante => $"{Nombres} {Apellidos} (CI {Ci})";
    public string CursoParalelo => $"{Curso} \"{Paralelo}\" - Turno {Turno}";
}

/// <summary>Registro de HistorialModificacion (tabla Auditoria).</summary>
public record HistorialModificacion(DateTime FechaHora, string UsuarioResponsable, string Entidad,
    string CampoModificado, string? ValorAnterior, string? ValorNuevo);

/// <summary>Regla de negocio no cumplida; puede traer paralelos alternativos.</summary>
public class InscripcionException(string mensaje, IReadOnlyList<Paralelo>? alternativos = null)
    : Exception(mensaje)
{
    public IReadOnlyList<Paralelo> Alternativos { get; } = alternativos ?? [];
}
