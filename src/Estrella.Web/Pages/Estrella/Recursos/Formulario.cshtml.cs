using Estrella.Application;
using Estrella.Application.Recursos;
using Estrella.Web.Seguridad;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Estrella.Web.Pages.Estrella.Recursos;

public sealed class FormularioModel(ConsultaRecursos consulta, ControlRecurso control) : DetalleRecursoModel(consulta)
{
    private const int EjemplaresPorPagina = 20;

    public bool EsAlta { get; private set; }
    public bool PuedeEditar => Operador.PuedeOperar;
    public EntradaRecurso Entrada { get; private set; } = new();
    public IReadOnlyList<OpcionMateria> Materias { get; private set; } = [];
    public Pagina<EjemplarRecurso>? Ejemplares { get; private set; }
    public PanelEstado? ErrorOperacion { get; private set; }

    [TempData]
    public string? Confirmacion { get; set; }

    private OperadorRecursos Operador => SesionCookie.OperadorRecursosDe(User);

    public async Task<IActionResult> OnGetAsync(int? id, int pagina = 1, CancellationToken ct = default)
    {
        EsAlta = id is null;
        if (EsAlta)
        {
            if (!PuedeEditar)
                return Forbid();

            await CargarMateriasAsync(ct);
            return Page();
        }

        await RecargarAsync(id!.Value, pagina, cargarEntrada: true, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id, [Bind(Prefix = "Entrada")] EntradaRecurso entrada, CancellationToken ct)
    {
        if (!PuedeEditar)
            return Forbid();

        EsAlta = id is null;
        Entrada = entrada;
        if (ModelState.IsValid)
        {
            var resultado = await EjecutarAsync(() => EsAlta
                ? control.RegistrarAsync(Operador, entrada.ADatos(alta: true), ct)
                : control.ModificarAsync(Operador, id!.Value, entrada.ADatos(alta: false), ct), clave => $"Entrada.{Pascal(clave)}");
            if (resultado is { Correcto: true })
                return RedirectToPage(new { id = resultado.Id });
        }

        var codigo = CodigoFallido();
        if (EsAlta)
            await CargarMateriasAsync(ct);
        else
            await RecargarAsync(id!.Value, 1, cargarEntrada: false, ct);
        Response.StatusCode = codigo;
        return Page();
    }

    public Task<IActionResult> OnPostEstadoAsync(int id, string? estado, string? motivo, CancellationToken ct) =>
        OperarAsync(id, 1, () => control.CambiarEstadoAsync(Operador, id, new(estado, motivo), ct), "estado-recurso", ct);

    public Task<IActionResult> OnPostEjemplaresAsync(int id, int cantidad, CancellationToken ct) =>
        OperarAsync(id, 1, () => control.AgregarEjemplaresAsync(Operador, id, new(cantidad), ct), "ejemplares", ct);

    public Task<IActionResult> OnPostEstadoEjemplarAsync(int id, int idEjemplar, string? estado, string? motivo,
        int pagina, CancellationToken ct) =>
        OperarAsync(id, pagina, () => control.CambiarEstadoEjemplarAsync(Operador, id, idEjemplar, new(estado, motivo), ct),
            "ejemplares", ct);

    private async Task<IActionResult> OperarAsync(int id, int pagina, Func<Task<ResultadoRecurso>> operacion,
        string seccion, CancellationToken ct)
    {
        if (!PuedeEditar)
            return Forbid();

        if (ModelState.IsValid)
        {
            var resultado = await EjecutarAsync(operacion, clave => clave);
            if (resultado is { Correcto: true })
                return RedirectToPage(null, null, new { id, pagina = pagina > 1 ? pagina : (int?)null }, seccion);
        }

        var codigo = CodigoFallido();
        await RecargarAsync(id, pagina, cargarEntrada: true, ct);
        Response.StatusCode = codigo;
        return Page();
    }

    /// <summary>Conserva el código de la operación fallida (409, 404, 503…) o usa 400 para datos inválidos.</summary>
    private int CodigoFallido() =>
        Response.StatusCode == StatusCodes.Status200OK ? StatusCodes.Status400BadRequest : Response.StatusCode;

    private async Task<ResultadoRecurso?> EjecutarAsync(Func<Task<ResultadoRecurso>> operacion, Func<string, string> clave)
    {
        try
        {
            var resultado = await operacion();
            switch (resultado.Estado)
            {
                case EstadoOperacion.Correcto:
                    Confirmacion = resultado.Mensaje;
                    break;
                case EstadoOperacion.Invalido:
                    foreach (var (campo, mensajes) in resultado.Errores!)
                        foreach (var mensaje in mensajes)
                            ModelState.AddModelError(clave(campo), mensaje);
                    Response.StatusCode = StatusCodes.Status400BadRequest;
                    break;
                default:
                    ModelState.AddModelError(string.Empty, resultado.Mensaje ?? "No se pudo completar la operación.");
                    Response.StatusCode = resultado.Estado switch
                    {
                        EstadoOperacion.NoEncontrado => StatusCodes.Status404NotFound,
                        EstadoOperacion.SinPermiso => StatusCodes.Status403Forbidden,
                        _ => StatusCodes.Status409Conflict
                    };
                    break;
            }
            return resultado;
        }
        catch (DatosNoDisponiblesException)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            ErrorOperacion = PanelEstado.Error("No se pudo guardar", "Vuelve a intentar cuando SQL Server esté disponible.");
            return null;
        }
    }

    private async Task RecargarAsync(int id, int pagina, bool cargarEntrada, CancellationToken ct)
    {
        await ConsultarAsync(id, false, ct);
        if (Detalle is not { } detalle)
            return;

        if (cargarEntrada)
            Entrada = EntradaRecurso.Desde(detalle);
        try
        {
            Ejemplares = await control.EjemplaresAsync(id, new FiltroEjemplares(Pagina: Math.Max(pagina, 1),
                TamanoPagina: EjemplaresPorPagina), ct);
        }
        catch (DatosNoDisponiblesException)
        {
            ErrorOperacion = PanelEstado.Error("No se pudieron consultar los ejemplares", "Vuelve a intentar cuando SQL Server esté disponible.");
        }
        if (PuedeEditar)
            await CargarMateriasAsync(ct);
    }

    private async Task CargarMateriasAsync(CancellationToken ct)
    {
        try
        {
            Materias = await control.MateriasAsync(ct);
        }
        catch (DatosNoDisponiblesException)
        {
            ErrorOperacion ??= PanelEstado.Error("No se pudieron consultar las materias", "Vuelve a intentar cuando SQL Server esté disponible.");
        }
    }

    /// <summary>«libro.anioPublicacion» → «AnioPublicacion»: el formulario usa una sola entrada plana.</summary>
    private static string Pascal(string clave)
    {
        var campo = clave[(clave.LastIndexOf('.') + 1)..];
        return campo.Length == 0 ? campo : char.ToUpperInvariant(campo[0]) + campo[1..];
    }

    public sealed class EntradaRecurso
    {
        public string? Codigo { get; set; }
        public string? Nombre { get; set; }
        public string? Tipo { get; set; } = "Libro";
        public string? Descripcion { get; set; }
        public string? Ubicacion { get; set; }
        public int? Cantidad { get; set; } = 1;
        public string? Autor { get; set; }
        public string? Isbn { get; set; }
        public string? Editorial { get; set; }
        public int? AnioPublicacion { get; set; }
        public int? IdMateria { get; set; }
        public string? Formato { get; set; }
        public string? Nivel { get; set; }

        public DatosRecurso ADatos(bool alta) => new(Codigo, Nombre, Tipo, Descripcion, Ubicacion,
            Tipo == "Libro" ? new DatosLibro(Autor, Isbn, Editorial, AnioPublicacion) : null,
            Tipo == "MaterialDidactico" ? new DatosMaterial(IdMateria, Formato, Nivel) : null,
            alta ? Cantidad : null);

        public static EntradaRecurso Desde(RecursoDetalle detalle) => new()
        {
            Codigo = detalle.Recurso.Codigo, Nombre = detalle.Recurso.Nombre, Tipo = detalle.Recurso.Tipo,
            Descripcion = detalle.Recurso.Descripcion, Ubicacion = detalle.Recurso.Ubicacion, Cantidad = null,
            Autor = detalle.Recurso.Autor, Isbn = detalle.Isbn, Editorial = detalle.Editorial,
            AnioPublicacion = detalle.AnioPublicacion, IdMateria = detalle.IdMateria, Formato = detalle.Formato,
            Nivel = detalle.Nivel
        };
    }
}
