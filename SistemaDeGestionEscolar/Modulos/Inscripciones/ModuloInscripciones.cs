using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Data;

namespace SistemaDeGestionEscolar.Modulos.Inscripciones;

public static class ModuloInscripciones
{
    /// <summary>Registra los servicios de CU05 y CU06 (Cristhian Bullain).</summary>
    public static IServiceCollection AddModuloInscripcionesCU05CU06(this IServiceCollection services)
    {
        services.AddSingleton<BaseDatosInscripciones>();
        services.AddScoped<InscripcionesRepositorio>();
        services.AddScoped<OperadorActual>();
        services.AddScoped<ControladorRegistrarInscripcion>();
        services.AddScoped<ControladorModificarInscripcion>();
        return services;
    }
}
