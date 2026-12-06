namespace SistemaDeGestionEscolar.Servicios.Comun;

/// <summary>Error de regla de negocio. El mensaje está en español y se puede mostrar al usuario.</summary>
public class ErrorNegocio(string mensaje) : Exception(mensaje);
