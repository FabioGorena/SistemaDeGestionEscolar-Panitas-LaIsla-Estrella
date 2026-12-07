using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Comun;
using SistemaDeGestionEscolar.Servicios.Consultas;

namespace SistemaDeGestionEscolar.Pages.Estudiantes;

public class TareaModel(UsuarioActual usuario, ConsultaEstudiantilService consultas, ILogger<TareaModel> logger) : PaginaBase
{
    public DetalleTareaEstudiante? Detalle { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        if (usuario.IdPersona is not int persona) return Forbid();
        Detalle = await consultas.ConsultarTareaAsync(persona, id, ct);
        return Detalle is null ? NotFound("La tarea no está disponible.") : Page();
    }

    public async Task<IActionResult> OnGetDescargarAsync(int id, int archivo, CancellationToken ct)
    {
        if (usuario.IdPersona is not int persona) return Forbid();
        try
        {
            var adjunto = await consultas.DescargarTareaAsync(persona, id, archivo, ct);
            return adjunto is null ? NotFound("El adjunto no está disponible.")
                : File(adjunto.Contenido, adjunto.TipoContenido, adjunto.Nombre);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ErrorNegocio)
        {
            logger.LogWarning(ex, "No se pudo abrir el adjunto {Archivo} de la tarea {Tarea}", archivo, id);
            return new ContentResult
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable,
                ContentType = "text/plain; charset=utf-8",
                Content = "El almacenamiento de adjuntos no está disponible en este momento. Vuelve a intentar más tarde."
            };
        }
    }
}
