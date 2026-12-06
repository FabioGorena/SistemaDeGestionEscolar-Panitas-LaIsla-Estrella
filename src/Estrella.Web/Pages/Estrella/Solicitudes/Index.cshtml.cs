using System.Data;
using Estrella.Application.Gestion;
using Estrella.Infrastructure.Datos;
using Estrella.Infrastructure.Datos.Entidades;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Web.Pages.Estrella.Solicitudes;

public sealed class IndexModel(GestionEscolarContext db, RelojEscolar reloj) : PageModel
{
    public bool Gestion => User.IsInRole("Bibliotecario");
    public List<Solicitud> Filas { get; private set; } = [];
    public List<SelectListItem> Recursos { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public string Estado { get; set; } = "Pendiente";

    public async Task OnGetAsync(CancellationToken ct)
    {
        var persona = SesionCookie.PersonaDe(User);
        Filas = await db.Solicitud.AsNoTracking().Include(s => s.IdPersonaSolicitanteNavigation)
            .Include(s => s.IdRecursoNavigation)
            .Where(s => (Gestion || s.IdPersonaSolicitante == persona) && s.Estado == Estado)
            .OrderByDescending(s => s.IdSolicitud).ToListAsync(ct);
        if (Gestion)
            Recursos = await db.Recurso.Where(r => r.Estado != "Baja").OrderBy(r => r.Nombre)
                .Select(r => new SelectListItem(r.Nombre, r.IdRecurso.ToString())).ToListAsync(ct);
    }

    public IActionResult OnGetRegistrar(int idRecurso) => RedirectToPage("Nueva", new { idRecurso });

    public async Task<IActionResult> OnPostResolverAsync(int id, bool aprobar, string? motivo, CancellationToken ct)
    {
        if (!Gestion) return Forbid();
        using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var solicitud = await db.Solicitud.SingleOrDefaultAsync(s => s.IdSolicitud == id, ct);
        if (solicitud?.Estado != "Pendiente") return Volver("La solicitud ya no está pendiente.");
        if (!aprobar && (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length > 300))
            return Volver("Indica el motivo del rechazo en un máximo de 300 caracteres.");
        if (aprobar)
        {
            if (solicitud.FechaFinSolicitada <= reloj.Ahora) return Volver("El período de uso ya terminó.");
            if (await db.Restriccion.AnyAsync(r => r.IdPersona == solicitud.IdPersonaSolicitante &&
                r.Estado == "Vigente" && r.FechaInicio < solicitud.FechaFinSolicitada &&
                (r.FechaFin == null || r.FechaFin > solicitud.FechaInicioUso), ct))
                return Volver("El solicitante tiene una restricción vigente para ese período.");
            if (!await HayDisponibilidad(solicitud, ct)) return Volver("Cantidad insuficiente para ese horario.");
            solicitud.CantidadAprobada = solicitud.CantidadSolicitada;
        }
        solicitud.Estado = aprobar ? "Aprobada" : "Rechazada";
        solicitud.MotivoRechazo = aprobar ? null : motivo!.Trim();
        solicitud.IdPersonalAtiende = SesionCookie.PersonaDe(User);
        db.Notificacion.Add(new Notificacion {
            IdPersonaDestino = solicitud.IdPersonaSolicitante, Tipo = "Solicitud", Canal = "Sistema",
            Asunto = "Solicitud " + solicitud.Estado.ToLowerInvariant(),
            Mensaje = $"Solicitud #{id}: {solicitud.Estado}. {solicitud.MotivoRechazo}".Trim(),
            Estado = "Enviada", FechaCreacion = reloj.Ahora, FechaEnvio = reloj.Ahora,
            EntidadReferencia = "Solicitud", IdReferencia = id
        });
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return Volver("Respuesta registrada.");
    }

    private IActionResult Volver(string mensaje)
    {
        TempData["Respuesta"] = mensaje;
        return RedirectToPage(new { Estado = "Pendiente" });
    }

    private async Task<bool> HayDisponibilidad(Solicitud solicitud, CancellationToken ct)
    {
        var stock = await db.Ejemplar.CountAsync(e => e.IdRecurso == solicitud.IdRecurso &&
            e.Estado == "Disponible" && e.IdRecursoNavigation.Estado != "Baja", ct);
        var reservas = await db.Solicitud.Where(s => s.IdRecurso == solicitud.IdRecurso &&
            s.Estado == "Aprobada" && s.Prestamo == null && s.FechaInicioUso < solicitud.FechaFinSolicitada &&
            s.FechaFinSolicitada > solicitud.FechaInicioUso)
            .Select(s => new { s.FechaInicioUso, s.FechaFinSolicitada, Cantidad = s.CantidadAprobada ?? s.CantidadSolicitada }).ToListAsync(ct);
        var cambios = new SortedDictionary<DateTime, long>();
        foreach (var reserva in reservas)
        {
            var inicio = reserva.FechaInicioUso > solicitud.FechaInicioUso ? reserva.FechaInicioUso : solicitud.FechaInicioUso;
            cambios[inicio] = cambios.GetValueOrDefault(inicio) + reserva.Cantidad;
            cambios[reserva.FechaFinSolicitada] = cambios.GetValueOrDefault(reserva.FechaFinSolicitada) - reserva.Cantidad;
        }
        long ocupados = 0;
        long maximo = 0;
        foreach (var cambio in cambios.Values)
        {
            ocupados += cambio;
            maximo = Math.Max(maximo, ocupados);
        }
        return stock - maximo >= solicitud.CantidadSolicitada;
    }
}
