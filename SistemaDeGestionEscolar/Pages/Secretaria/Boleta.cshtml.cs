using System.Data.Common;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Servicios.Calificaciones;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages.Secretaria;

public class BoletaModel(EmisionBoletaService boletas, ILogger<BoletaModel> logger) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? Periodo { get; set; }
    [BindProperty(SupportsGet = true)] public int? Inscripcion { get; set; }
    public List<ItemSeleccion> Periodos { get; private set; } = [];
    public List<ItemSeleccion> Estudiantes { get; private set; } = [];
    public VistaBoleta? Boleta { get; private set; }

    public Task OnGetAsync(CancellationToken ct) => CargarAsync(ct);

    public async Task<IActionResult> OnPostEmitirAsync(CancellationToken ct)
    {
        try
        {
            var (vista, emision) = await boletas.EmitirAsync(Periodo ?? 0, Inscripcion ?? 0, ct);
            Response.Headers.CacheControl = "no-store";
            return File(Encoding.UTF8.GetBytes(Documento(vista, emision.IdBoleta, emision.FechaEmision, emision.EsCopia)),
                "text/html; charset=utf-8", $"boleta-{emision.IdBoleta}.html");
        }
        catch (ErrorNegocio ex)
        {
            MensajeError = ex.Message;
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException or TimeoutException)
        {
            logger.LogError(ex, "Error al emitir boleta");
            MensajeError = "No se pudo emitir la boleta. Vuelva a intentar.";
        }
        var error = MensajeError;
        await CargarAsync(ct);
        MensajeError = error;
        return Page();
    }

    private async Task CargarAsync(CancellationToken ct)
    {
        try
        {
            await IntentarAsync(async () =>
            {
                Periodos = await boletas.PeriodosAsync(ct);
                if (Periodo is not int periodo) return;
                Estudiantes = await boletas.EstudiantesAsync(periodo, ct);
                if (Inscripcion is int inscripcion)
                    Boleta = await boletas.ConsultarAsync(periodo, inscripcion, ct);
            });
        }
        catch (Exception ex) when (ex is DbException or TimeoutException)
        {
            logger.LogError(ex, "Error al consultar boleta");
            MensajeError = "No se pudo consultar la boleta. Vuelva a intentar.";
        }
    }

    private static string Documento(VistaBoleta boleta, int folio, DateTime fecha, bool copia)
    {
        var html = new StringBuilder($$"""
            <!doctype html>
            <html lang="es"><head><meta charset="utf-8"><title>Boleta {{folio}}</title>
            <style>body { font-family: system-ui, sans-serif; max-width: 48rem; margin: 2rem auto; padding: 0 1rem; }
            table { border-collapse: collapse; width: 100%; } th, td { border: 1px solid #aaa; padding: .5rem; text-align: left; }</style>
            </head><body><h1>Boleta de calificaciones</h1>
            <p>Folio {{folio}} · {{Formato.FechaHora(fecha)}}{{(copia ? " · Copia" : "")}}</p>
            <p><strong>{{Codificar(boleta.Estudiante)}}</strong> · {{Codificar(boleta.Grupo)}}</p>
            <p>{{Codificar(boleta.Periodo)}} · Gestión {{boleta.Gestion}}</p>
            <table><thead><tr><th>Materia</th><th>Nota final</th><th>Estado</th><th>Faltas</th><th>Atrasos</th></tr></thead><tbody>
            """);
        foreach (var materia in boleta.Materias)
            html.AppendLine($"<tr><th scope=\"row\">{Codificar(materia.Materia)}</th><td>{Formato.Nota(materia.Nota)}</td><td>{materia.Estado}</td><td>{materia.Faltas}</td><td>{materia.Atrasos}</td></tr>");
        html.AppendLine($"</tbody></table><p><strong>Promedio general: {Formato.Nota(boleta.Promedio)}</strong></p></body></html>");
        return html.ToString();
    }

    private static string Codificar(string valor) => HtmlEncoder.Default.Encode(valor);
}
