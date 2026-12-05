namespace Estrella.Application;

public sealed class DatosNoDisponiblesException(Exception? causa = null)
    : Exception("No se pudo consultar la base de datos escolar.", causa);
