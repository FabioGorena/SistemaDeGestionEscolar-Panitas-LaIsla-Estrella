using Estrella.Application.Gestion;
using Estrella.Application.Recursos;
using Estrella.Infrastructure.Datos;
using Estrella.Infrastructure.Datos.Entidades;
using Estrella.Web.Seguridad;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Estrella.Web.Pages.Estrella.Solicitudes;

public sealed class NuevaModel(ConsultaRecursos consulta, GestionEscolarContext db, RelojEscolar reloj) : DetalleRecursoModel(consulta)
{
    public bool Presencial => User.IsInRole("Bibliotecario");
    public List<SelectListItem> Personas { get; private set; } = [];
    [BindProperty] public int? Beneficiario { get; set; }
    [BindProperty, Range(1, int.MaxValue)] public int Cantidad { get; set; } = 1;
    [BindProperty] public string Modalidad { get; set; } = "Sala";
    [BindProperty, Required] public DateTime? Inicio { get; set; }
    [BindProperty, Required] public DateTime? Fin { get; set; }

    private IQueryable<Persona> Beneficiarios => db.Persona.Where(p => p.Activo &&
        ((p.Estudiante != null && p.Estudiante.Estado == "Activo") ||
         (p.Personal != null && p.Personal.TipoPersonal == "Docente" && p.Personal.Estado == "Activo")));

    public async Task OnGetAsync(int idRecurso, CancellationToken ct)
    {
        await ConsultarAsync(idRecurso, true, ct);
        if (Presencial)
            Personas = await Beneficiarios.OrderBy(p => p.Apellidos).Select(p =>
                new SelectListItem(p.Apellidos + ", " + p.Nombres + " · " + (p.Estudiante != null ? "Estudiante" : "Docente"),
                    p.IdPersona.ToString())).ToListAsync(ct);
    }

    public async Task<IActionResult> OnPostAsync(int idRecurso, CancellationToken ct)
    {
        await OnGetAsync(idRecurso, ct);
        if (Detalle == null) return Page();
        var persona = Presencial ? Beneficiario : SesionCookie.PersonaDe(User);
        if (!await Beneficiarios.AnyAsync(p => p.IdPersona == persona, ct))
            ModelState.AddModelError(nameof(Beneficiario), "Selecciona un solicitante activo.");
        if (Modalidad is not ("Sala" or "Aula" or "Domicilio"))
            ModelState.AddModelError(nameof(Modalidad), "Modalidad inválida.");
        if (Inicio < reloj.Ahora || Fin <= Inicio)
            ModelState.AddModelError(nameof(Fin), "El inicio debe ser futuro y el fin posterior al inicio.");
        if (!ModelState.IsValid) return Page();
        db.Solicitud.Add(new Solicitud {
            IdPersonaSolicitante = persona!.Value, IdRecurso = idRecurso, CantidadSolicitada = Cantidad,
            TipoPrestamo = Modalidad, FechaInicioUso = Inicio!.Value, FechaFinSolicitada = Fin!.Value,
            FechaSolicitud = reloj.Ahora, Estado = "Pendiente"
        });
        await db.SaveChangesAsync(ct);
        TempData["Respuesta"] = "Solicitud registrada.";
        return RedirectToPage("Index");
    }
}
