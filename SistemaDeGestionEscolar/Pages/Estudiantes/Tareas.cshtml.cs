using Microsoft.AspNetCore.Mvc;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Consultas;

namespace SistemaDeGestionEscolar.Pages.Estudiantes;

public class TareasModel(UsuarioActual usuario, ConsultaEstudiantilService consultas) : PaginaBase
{
    public AgendaEstudiante Agenda { get; private set; } = new(null, [], []);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (usuario.IdPersona is not int persona) return Forbid();
        Agenda = await consultas.ConsultarAgendaAsync(persona, ct);
        return Page();
    }
}
