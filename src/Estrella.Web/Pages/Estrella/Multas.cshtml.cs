using Estrella.Application.Biblioteca;
using Estrella.Application.Recursos;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Pages.Estrella;

public sealed class MultasModel(ControlBiblioteca biblioteca) : BibliotecaPaginaModel
{
    public Pagina<RestriccionBiblioteca>? Restricciones { get; private set; }
    public PrestamoBiblioteca? Prestamo { get; private set; }
    public UnidadPrestada? Incidencia { get; private set; }
    public IReadOnlyList<ReglaMulta> Compatibles { get; private set; } = [];
    public DateTime Ahora => biblioteca.Ahora;
    public int? Persona { get; private set; }
    public string? Estado { get; private set; }
    public int? Busqueda { get; private set; }
    public IReadOnlyList<OpcionPrestamo> Prestamos { get; private set; } = [];
    public IReadOnlyList<OpcionPersona> Personas { get; private set; } = [];
    public IReadOnlyList<ImpedimentoPrestamo> Impedimentos { get; private set; } = [];

    [BindProperty]
    public int Regla { get; set; }

    [BindProperty]
    public string? Motivo { get; set; }

    public Task OnGetAsync(int? prestamo, int? incidencia, int? persona, string? estado, int pagina = 1,
        CancellationToken ct = default) => CargarAsync(prestamo, incidencia, persona, estado, pagina, ct);

    public async Task<IActionResult> OnPostAplicarAsync(int prestamo, int incidencia,
        CancellationToken ct)
    {
        if (!PuedeOperar)
            return Forbid();

        if (await GuardarAsync(() => biblioteca.AplicarAsync(Operador, prestamo, incidencia, Regla, Motivo, ct),
                "Se aplicó la restricción."))
            return RedirectToPage(new { prestamo, incidencia });

        await CargarAsync(prestamo, incidencia, null, null, 1, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostFinalizarAsync(int id, [FromQuery] int? persona, [FromQuery] string? estado,
        [FromQuery] int pagina = 1, CancellationToken ct = default)
    {
        if (!PuedeOperar)
            return Forbid();

        if (await GuardarAsync(() => biblioteca.FinalizarAsync(Operador, id, ct), "Se finalizó la restricción."))
            return RedirectToPage(new { persona, estado, pagina });

        await CargarAsync(null, null, persona, estado, pagina, ct);
        return Page();
    }

    private async Task CargarAsync(int? prestamo, int? incidencia, int? persona, string? estado, int pagina,
        CancellationToken ct)
    {
        Persona = persona;
        Estado = estado;
        Busqueda = prestamo;
        Personas = await ConsultarAsync(() => biblioteca.PersonasAsync(Operador, ct)) ?? [];
        if (persona is <= 0 || estado is not (null or "Activa" or "Vencida" or "Finalizada" or "Anulada"))
            ModelState.AddModelError(string.Empty, "Revisa la búsqueda de persona y el filtro de vigencia.");
        else
            Restricciones = await ConsultarAsync(() =>
                biblioteca.RestriccionesAsync(Operador, pagina, persona, estado, ct));

        if (persona is > 0)
            Impedimentos = await ConsultarAsync(() => biblioteca.ImpedimentosPrestamoAsync(Operador, persona.Value, ct)) ?? [];

        if (!PuedeOperar)
            return;
        Prestamos = await ConsultarAsync(() => biblioteca.PrestamosAsync(Operador, true, ct)) ?? [];
        if (prestamo is null)
            return;
        if (prestamo <= 0)
        {
            ModelState.AddModelError(string.Empty, "Selecciona un préstamo de la lista.");
            return;
        }
        Prestamo = await ConsultarAsync(() => biblioteca.BuscarAsync(Operador, prestamo.Value, ct));
        if (Prestamo is null)
        {
            if (ErrorConsulta is null)
                ModelState.AddModelError(string.Empty, "No se encontró el préstamo indicado.");
            return;
        }

        if (incidencia is not int id)
            return;
        Incidencia = Prestamo.Unidades.SingleOrDefault(u => u.IdIncidencia == id && u.Resultado is "Danado" or "Perdido");
        if (Incidencia is null)
        {
            ModelState.AddModelError(string.Empty, "La incidencia debe ser un daño o una pérdida de este préstamo.");
            return;
        }
        Compatibles = await ConsultarAsync(() => biblioteca.CompatiblesAsync(Operador, Incidencia, ct)) ?? [];
    }
}
