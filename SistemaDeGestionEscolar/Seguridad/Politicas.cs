namespace SistemaDeGestionEscolar.Seguridad;

/// <summary>Nombres de roles de la tabla Rol y políticas de autorización de la aplicación.</summary>
public static class Politicas
{
    public const string RolDocente = "Docente";
    public const string RolDirector = "Director";
    public const string RolSecretario = "Secretario";
    public const string RolEstudiante = "Estudiante";
    public const string RolTutor = "Tutor";

    public const string Profesor = "Profesor";
    public const string Director = "Director";
    public const string ProfesorODirector = "ProfesorODirector";
    public const string Secretaria = "Secretaria";
    public const string Estudiante = "Estudiante";
    public const string EstudianteOTutor = "EstudianteOTutor";

    public const string ClaimIdUsuario = "idUsuario";
    public const string ClaimIdPersona = "idPersona";
    public const string ClaimNombre = "nombre";
    public const string ClaimRol = "rol";

    public static void Registrar(Microsoft.AspNetCore.Authorization.AuthorizationOptions opciones)
    {
        opciones.AddPolicy(Profesor, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolDocente));
        opciones.AddPolicy(Director, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolDirector));
        opciones.AddPolicy(Secretaria, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolSecretario));
        opciones.AddPolicy(Estudiante, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolEstudiante));
        opciones.AddPolicy(EstudianteOTutor, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolEstudiante, RolTutor));
        opciones.AddPolicy(ProfesorODirector,
            p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolDocente, RolDirector));
    }
}
