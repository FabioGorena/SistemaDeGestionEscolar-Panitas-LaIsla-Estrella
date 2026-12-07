using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Consultas;

namespace SistemaDeGestionEscolar.Pages.Consultas;

public class CalificacionesModel(UsuarioActual usuario, ConsultaEstudiantilService consultas) : PaginaBase
{
    public bool EsTutor => usuario.EsTutor;
    public ConsultaAcademica? Datos { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? idEstudiante, int? idPeriodo, CancellationToken ct)
    {
        if (usuario.IdPersona is not int persona) return Forbid();
        if (!ModelState.IsValid) return BadRequest();
        Datos = await consultas.ConsultarNotasAsync(persona, EsTutor, idEstudiante, idPeriodo, ct);
        return Datos is null ? NotFound("La consulta no está disponible.") : Page();
    }
}
