using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Data;

namespace SistemaDeGestionEscolar.Modulos.Inscripciones;

/// <summary>
/// Punto de entrada de CU05 y CU06 (Cristhian Bullain). Las páginas reciben IConfiguration
/// (siempre disponible en ASP.NET Core) y crean aquí sus controladores, así el módulo no
/// necesita registrar nada en Program.cs y no choca con los demás módulos al integrar ramas.
/// </summary>
public sealed class ModuloInscripciones
{
    public ModuloInscripciones(IConfiguration configuracion)
    {
        var bd = new BaseDatosInscripciones(configuracion);
        var operador = new OperadorActual(configuracion);
        Repositorio = new InscripcionesRepositorio(bd);
        Registro = new ControladorRegistrarInscripcion(bd, operador);
        Modificacion = new ControladorModificarInscripcion(bd, operador);
    }

    public InscripcionesRepositorio Repositorio { get; }

    /// <summary>CU05.</summary>
    public ControladorRegistrarInscripcion Registro { get; }

    /// <summary>CU06.</summary>
    public ControladorModificarInscripcion Modificacion { get; }
}
