namespace SistemaDeGestionEscolar.Models;

// Enumeraciones del diagrama de clases (página "5. Enumeraciones").
// Se guardan como texto en SQL Server, con los mismos valores de los CHECK.

public enum EstadoInscripcion { Pendiente, Activa, Anulada, Retirada }

public enum EstadoEstudiante { Activo, Retirado, Trasladado, Egresado }

public enum EstadoGestion { Planificada, EnCurso, Cerrada }

public enum TipoRetiro { Retiro, Traslado }
