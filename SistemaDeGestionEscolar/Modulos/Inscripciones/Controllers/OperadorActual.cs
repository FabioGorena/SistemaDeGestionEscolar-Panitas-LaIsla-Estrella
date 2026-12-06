namespace SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;

/// <summary>
/// PersonalAdministrativo que opera CU05/CU06. Todavía no existe el módulo de inicio de sesión,
/// así que el usuario se lee de Sesion:IdUsuario (la misma clave que usan los demás módulos).
/// Cuando exista el login, solo hay que cambiar esta clase.
/// </summary>
public class OperadorActual(IConfiguration configuracion)
{
    public int IdUsuario { get; } = configuracion.GetValue("Sesion:IdUsuario", 2);
}
