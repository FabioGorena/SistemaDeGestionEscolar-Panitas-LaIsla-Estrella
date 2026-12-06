using System.ComponentModel.DataAnnotations;
using Estrella.Application.Biblioteca;
using Estrella.Application.Recursos;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Pages.Estrella;

public sealed class ReglasMultaModel(ControlBiblioteca biblioteca) : BibliotecaPaginaModel
{
    public Pagina<ReglaMulta>? Reglas { get; private set; }
    public int? Editar { get; private set; }

    public RegistroRegla Entrada { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int? editar, int pagina = 1, CancellationToken ct = default)
    {
        if (editar is int id)
        {
            if (!PuedeOperar)
                return Forbid();

            var regla = await ConsultarAsync(() => biblioteca.ReglaAsync(Operador, id, ct));
            if (regla is null && ErrorConsulta is null)
                return NotFound();
            if (regla is not null)
            {
                Editar = regla.Id;
                Entrada = new() { Nombre = regla.Nombre, Causa = regla.Causa, Tipo = regla.Tipo, Dias = regla.Dias };
            }
        }
        await CargarAsync(pagina, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = "Entrada")] RegistroRegla entrada, int? editar, int pagina, CancellationToken ct)
    {
        if (!PuedeOperar)
            return Forbid();

        Editar = editar;
        Entrada = entrada;
        if (await GuardarAsync(() => biblioteca.GuardarReglaAsync(Operador, editar,
                new(Entrada.Nombre, Entrada.Causa, Entrada.Tipo, Entrada.Dias), ct),
                editar is null ? "Se registró la regla de multa." : "Se guardaron los cambios de la regla."))
            return RedirectToPage(new { pagina });

        await CargarAsync(pagina, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCambiarEstadoAsync(int id, bool activa, int pagina, CancellationToken ct)
    {
        if (!PuedeOperar)
            return Forbid();

        if (await GuardarAsync(() => biblioteca.CambiarEstadoReglaAsync(Operador, id, activa, ct),
                activa ? "Se activó la regla." : "Se inactivó la regla."))
            return RedirectToPage(new { pagina });

        await CargarAsync(pagina, ct);
        return Page();
    }

    private async Task CargarAsync(int pagina, CancellationToken ct) =>
        Reglas = await ConsultarAsync(() => biblioteca.ReglasAsync(Operador, pagina, ct));

    public sealed class RegistroRegla
    {
        [Required, StringLength(100)]
        public string Nombre { get; set; } = "";
        [Required]
        public string Causa { get; set; } = "";
        [Required]
        public string Tipo { get; set; } = "";
        [Range(1, int.MaxValue)]
        public int? Dias { get; set; }
    }
}
