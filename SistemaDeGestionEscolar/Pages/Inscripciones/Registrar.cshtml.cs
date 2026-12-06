using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using SistemaDeGestionEscolar.Modulos.Inscripciones;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Data;
using Modelos = SistemaDeGestionEscolar.Modulos.Inscripciones.Models;

namespace SistemaDeGestionEscolar.Pages.Inscripciones;

/// <summary>CU05 - FormularioRegistrarInscripcionView y VistaParalelosAlternativos.</summary>
public class RegistrarModel(IConfiguration configuracion) : PageModel
{
    private readonly ModuloInscripciones modulo = new(configuracion);
    private ControladorRegistrarInscripcion controlador => modulo.Registro;
    private InscripcionesRepositorio repositorio => modulo.Repositorio;

    [BindProperty] public Modelos.Estudiante Estudiante { get; set; } = new();
    [BindProperty] public Modelos.Inscripcion Inscripcion { get; set; } = new();

    public List<Modelos.Opcion> Gestiones { get; private set; } = [];
    public List<Modelos.Opcion> Cursos { get; private set; } = [];
    public List<Modelos.Paralelo> Paralelos { get; private set; } = [];
    public IReadOnlyList<Modelos.Paralelo> Alternativos { get; private set; } = [];

    /// <summary>Mensaje informativo (por ejemplo, estudiante encontrado al verificar el CI).</summary>
    public string? Aviso { get; private set; }
    public bool EstudianteExistente { get; private set; }
    public bool SinConexion { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        await CargarListasAsync(ct);
        if (Inscripcion.IdGestion == 0 && Gestiones.Count > 0)
        {
            Inscripcion.IdGestion = Gestiones[0].Id;
        }
    }

    /// <summary>Paralelos con cupos para el combo (se llama desde registro.js).</summary>
    public async Task<IActionResult> OnGetParalelosAsync(int idGestion, int idCurso, CancellationToken ct)
    {
        if (idGestion <= 0 || idCurso <= 0) return new JsonResult(Array.Empty<object>());
        var lista = await repositorio.ParalelosAsync(idGestion, idCurso, ct);
        return new JsonResult(lista.Select(p => new
        {
            p.IdParalelo, p.Nombre, p.CupoMaximo, p.CuposDisponibles,
        }));
    }

    /// <summary>Verificar CI: si el estudiante ya existe, precarga sus datos.</summary>
    public async Task<IActionResult> OnPostVerificarCiAsync(CancellationToken ct)
    {
        ModelState.Clear();
        if (string.IsNullOrWhiteSpace(Estudiante.Ci))
        {
            ModelState.AddModelError("Estudiante.Ci", "Ingrese el CI para verificarlo.");
        }
        else
        {
            try
            {
                var existente = await controlador.BuscarEstudianteAsync(Estudiante.Ci, ct);
                if (existente is null)
                {
                    Aviso = "No hay un estudiante con ese CI. Complete los datos para registrarlo como nuevo (requiere código RUDE).";
                }
                else if (existente.Estado != "Activo")
                {
                    ModelState.AddModelError(string.Empty,
                        $"El estudiante con CI {existente.Datos.Ci} está en estado {existente.Estado} y no puede inscribirse.");
                }
                else
                {
                    Estudiante = existente.Datos;
                    Inscripcion.CodigoRude = existente.CodigoRude;
                    EstudianteExistente = true;
                    Aviso = "Estudiante encontrado. Se cargaron sus datos registrados; elija curso y paralelo para inscribirlo.";
                }
            }
            catch (SqlException)
            {
                SinConexion = true;
            }
        }
        await CargarListasAsync(ct);
        return Page();
    }

    /// <summary>btnRegistrar.</summary>
    public Task<IActionResult> OnPostAsync(CancellationToken ct) => RegistrarAsync(ct);

    /// <summary>Elegir uno de los paralelos alternativos sugeridos por falta de cupo.</summary>
    public Task<IActionResult> OnPostUsarParaleloAsync(int paraleloAlternativo, CancellationToken ct)
    {
        Inscripcion.IdParalelo = paraleloAlternativo;
        ModelState.Remove("Inscripcion.IdParalelo");
        return RegistrarAsync(ct);
    }

    private async Task<IActionResult> RegistrarAsync(CancellationToken ct)
    {
        foreach (var error in ControladorRegistrarInscripcion.ValidarDatos(Estudiante, Inscripcion))
            ModelState.AddModelError(string.Empty, error);

        if (ModelState.IsValid)
        {
            try
            {
                var idConstancia = await controlador.ConfirmarInscripcionAsync(Estudiante, Inscripcion, ct);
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
        }
        await CargarListasAsync(ct);
        return Page();
    }

    private async Task CargarListasAsync(CancellationToken ct)
    {
        try
        {
            Gestiones = await repositorio.GestionesAbiertasAsync(ct);
            Cursos = await repositorio.CursosActivosAsync(ct);
            if (Inscripcion.IdGestion > 0 && Inscripcion.IdCurso > 0)
                Paralelos = await repositorio.ParalelosAsync(Inscripcion.IdGestion, Inscripcion.IdCurso, ct);
        }
        catch (SqlException)
        {
            SinConexion = true;
        }
    }
}
