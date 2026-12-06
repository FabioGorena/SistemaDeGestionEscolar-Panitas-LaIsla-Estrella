using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Modulos.Inscripciones;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Data;
using Modelos = SistemaDeGestionEscolar.Modulos.Inscripciones.Models;

namespace SistemaDeGestionEscolar.Pages.Inscripciones;

/// <summary>CU06 - FormularioModificarInscripcionView.</summary>
public class ModificarModel(IConfiguration configuracion) : PageModel
{
    private readonly ModuloInscripciones modulo = new(configuracion);
    private ControladorModificarInscripcion controlador => modulo.Modificacion;
    private InscripcionesRepositorio repositorio => modulo.Repositorio;

    public Modelos.InscripcionActual? Actual { get; private set; }

    [BindProperty] public Modelos.Estudiante Estudiante { get; set; } = new();
    [BindProperty] public int IdParalelo { get; set; }
    /// <summary>Se enlaza a mano solo si el estudiante tiene tutor (ver GuardarAsync).</summary>
    public Modelos.Tutor? Tutor { get; set; }

    public List<Modelos.Paralelo> Paralelos { get; private set; } = [];
    public IReadOnlyList<Modelos.Paralelo> Alternativos { get; private set; } = [];
    public bool SinConexion { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        if (!await CargarAsync(id, ct)) return SinConexion ? Page() : NotFound();
        // mostrarDatosActuales()
        var a = Actual!;
        Estudiante = new Modelos.Estudiante
        {
            Ci = a.Ci, Nombres = a.Nombres, Apellidos = a.Apellidos,
            FechaNacimiento = a.FechaNacimiento, Telefono = a.Telefono, Direccion = a.Direccion,
        };
        IdParalelo = a.IdParalelo;
        Tutor = a.Tutor;
        return Page();
    }

    /// <summary>btnGuardar: confirmarCambios().</summary>
    public Task<IActionResult> OnPostAsync(int id, CancellationToken ct) => GuardarAsync(id, ct);

    /// <summary>Elegir uno de los paralelos alternativos sugeridos.</summary>
    public Task<IActionResult> OnPostUsarParaleloAsync(int id, int paraleloAlternativo, CancellationToken ct)
    {
        IdParalelo = paraleloAlternativo;
        return GuardarAsync(id, ct);
    }

    private async Task<IActionResult> GuardarAsync(int id, CancellationToken ct)
    {
        if (!await CargarAsync(id, ct)) return SinConexion ? Page() : NotFound();
        if (!Actual!.EsModificable) return Page();
        if (Actual.Tutor is not null)
        {
            // Los campos del tutor solo existen en el formulario cuando hay un tutor vinculado.
            Tutor = new Modelos.Tutor();
            await TryUpdateModelAsync(Tutor, "Tutor");
        }

        var cambios = new CambiosInscripcion { Estudiante = Estudiante, IdParalelo = IdParalelo, Tutor = Tutor };
        foreach (var error in ControladorModificarInscripcion.ValidarNuevosDatos(cambios))
            ModelState.AddModelError(string.Empty, error);
        if (!ModelState.IsValid) return Page();

        try
        {
            var idConstancia = await controlador.ConfirmarCambiosAsync(id, cambios, ct);
            return RedirectToPage("Constancia", new { id = idConstancia, nueva = true });
        }
        catch (Modelos.InscripcionException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            Alternativos = ex.Alternativos;
        }
        catch (SqlException)
        {
            SinConexion = true;
        }
        return Page();
    }

    private async Task<bool> CargarAsync(int id, CancellationToken ct)
    {
        try
        {
            Actual = await controlador.ObtenerInscripcionAsync(id, ct);
            if (Actual is null) return false;
            Paralelos = await repositorio.ParalelosAsync(Actual.IdGestion, Actual.IdCurso, ct);
            return true;
        }
        catch (SqlException)
        {
            SinConexion = true;
            return false;
        }
    }
}
