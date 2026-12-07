using Estrella.Application.Acceso;
using Estrella.Application.Gestion;

namespace Estrella.Application.Recursos;

public sealed record DatosLibro(string? Autor = null, string? Isbn = null, string? Editorial = null, int? AnioPublicacion = null);
public sealed record DatosMaterial(int? IdMateria = null, string? Formato = null, string? Nivel = null);

/// <summary>Entrada de alta o modificación de un recurso (CU01). <see cref="Cantidad"/> solo se usa en el alta.</summary>
public sealed record DatosRecurso(
    string? Codigo, string? Nombre, string? Tipo, string? Descripcion, string? Ubicacion,
    DatosLibro? Libro = null, DatosMaterial? MaterialDidactico = null, int? Cantidad = null);

public sealed record CambioEstadoRecurso(string? Estado, string? Motivo = null);
public sealed record NuevosEjemplares(int Cantidad = 1);
public sealed record FiltroEjemplares(string? Estado = null, int Pagina = 1, int TamanoPagina = 50);

public sealed record RecursoValidado(
    string Codigo, string Nombre, string Tipo, string? Descripcion, string? Ubicacion,
    DatosLibro? Libro, DatosMaterial? Material);

public sealed record RecursoActual(int IdRecurso, string Estado, RecursoValidado Datos);
public sealed record EjemplarRecurso(int IdEjemplar, string CodigoInventario, string Estado, bool EnPrestamo);
public sealed record OpcionMateria(int IdMateria, string Nombre);
public sealed record CampoModificado(string Campo, string? Anterior, string? Nuevo);

/// <summary>Usuario de la sesión que opera el CU01.</summary>
public sealed record OperadorRecursos(int? IdUsuario, string? Rol)
{
    public bool PuedeOperar => IdUsuario > 0 && Rol == RolesEstrella.Bibliotecario;
    public bool PuedeConsultar => IdUsuario > 0 && Rol is RolesEstrella.Bibliotecario or RolesEstrella.Director;
}

public enum EstadoOperacion { Correcto, Invalido, NoEncontrado, Conflicto, SinPermiso }

public sealed record ResultadoRecurso(
    EstadoOperacion Estado, int? Id = null, IReadOnlyDictionary<string, string[]>? Errores = null, string? Mensaje = null)
{
    public bool Correcto => Estado == EstadoOperacion.Correcto;

    public static ResultadoRecurso Hecho(int? id = null, string? mensaje = null) => new(EstadoOperacion.Correcto, id, Mensaje: mensaje);
    public static ResultadoRecurso Invalido(Dictionary<string, string[]> errores) => new(EstadoOperacion.Invalido, Errores: errores);
    public static ResultadoRecurso Invalido(string campo, string mensaje) => Invalido(new() { [campo] = [mensaje] });
    public static ResultadoRecurso NoEncontrado(string mensaje) => new(EstadoOperacion.NoEncontrado, Mensaje: mensaje);
    public static ResultadoRecurso Conflicto(string mensaje) => new(EstadoOperacion.Conflicto, Mensaje: mensaje);
    public static ResultadoRecurso SinPermiso() =>
        new(EstadoOperacion.SinPermiso, Mensaje: "Solo el Bibliotecario puede modificar el inventario.");
}

public interface IEscrituraRecursos
{
    /// <summary>Ejecuta la operación en una transacción serializable y confirma solo si el resultado es correcto.</summary>
    Task<ResultadoRecurso> OperarAsync(Func<Task<ResultadoRecurso>> operacion, CancellationToken ct);
    Task<IReadOnlyList<OpcionMateria>> MateriasAsync(CancellationToken ct);
    Task<bool> MateriaActivaAsync(int idMateria, CancellationToken ct);
    Task<bool> CodigoRegistradoAsync(string codigo, int excluirId, CancellationToken ct);
    Task<RecursoActual?> ActualAsync(int idRecurso, CancellationToken ct);
    Task<IReadOnlyList<string>> CodigosInventarioAsync(string prefijo, CancellationToken ct);
    Task<int> CrearAsync(RecursoValidado recurso, IReadOnlyList<string> codigosEjemplar, int idUsuario, DateTime ahora, CancellationToken ct);
    Task ActualizarAsync(int idRecurso, RecursoValidado recurso, IReadOnlyList<CampoModificado> cambios,
        int idUsuario, DateTime ahora, CancellationToken ct);
    Task<int> EjemplaresEnPrestamoAsync(int idRecurso, CancellationToken ct);
    Task<int> SolicitudesAbiertasAsync(int idRecurso, CancellationToken ct);
    Task CambiarEstadoAsync(int idRecurso, string anterior, string nuevo, string? motivo,
        int idUsuario, DateTime ahora, CancellationToken ct);
    Task<Pagina<EjemplarRecurso>> EjemplaresAsync(int idRecurso, FiltroEjemplares filtro, CancellationToken ct);
    Task<EjemplarRecurso?> EjemplarAsync(int idRecurso, int idEjemplar, CancellationToken ct);
    Task<IReadOnlyList<int>> AgregarEjemplaresAsync(int idRecurso, IReadOnlyList<string> codigos,
        int idUsuario, DateTime ahora, CancellationToken ct);
    Task CambiarEstadoEjemplarAsync(int idEjemplar, string anterior, string nuevo, string? motivo,
        int idUsuario, DateTime ahora, CancellationToken ct);
}

/// <summary>ControlRecurso del UML: registrar, modificar, cambiar estado y mantener ejemplares (CU01).</summary>
public sealed class ControlRecurso(IEscrituraRecursos datos, RelojEscolar reloj)
{
    public const int MaximoEjemplaresPorOperacion = 200;

    /// <summary>Estados que el Bibliotecario asigna a mano. «Prestado» lo administran los préstamos.</summary>
    public static IReadOnlyList<string> EstadosManuales { get; } =
        Array.AsReadOnly(new[] { "Disponible", "EnReparacion", "Danado", "Baja" });

    public static IReadOnlyList<string> EstadosEjemplarManuales { get; } =
        Array.AsReadOnly(new[] { "Disponible", "EnReparacion", "Danado", "Perdido", "Baja" });

    public static IReadOnlyList<string> EstadosEjemplar { get; } =
        Array.AsReadOnly(new[] { "Disponible", "Prestado", "EnReparacion", "Danado", "Perdido", "Baja" });

    public static IReadOnlyList<string> Niveles { get; } = Array.AsReadOnly(new[] { "Inicial", "Primaria", "Secundaria" });

    public Task<IReadOnlyList<OpcionMateria>> MateriasAsync(CancellationToken ct) => datos.MateriasAsync(ct);

    public Task<Pagina<EjemplarRecurso>> EjemplaresAsync(int idRecurso, FiltroEjemplares filtro, CancellationToken ct) =>
        datos.EjemplaresAsync(idRecurso, filtro, ct);

    public static Dictionary<string, string[]> Validar(FiltroEjemplares filtro)
    {
        var errores = new Dictionary<string, string[]>();
        if (filtro.Estado is { Length: > 0 } && !EstadosEjemplar.Contains(filtro.Estado))
            errores["estado"] = ["Selecciona un estado de ejemplar válido."];
        if (filtro.TamanoPagina is < 1 or > 100)
            errores["tamanoPagina"] = ["El tamaño de página debe estar entre 1 y 100."];
        if (filtro.Pagina < 1 || (filtro.Pagina - 1L) * filtro.TamanoPagina > int.MaxValue)
            errores["pagina"] = ["El número de página está fuera del rango permitido."];
        return errores;
    }

    /// <summary>Valida y normaliza los datos. Las claves de error siguen el contrato JSON (por ejemplo «libro.autor»).</summary>
    public static (RecursoValidado? Recurso, Dictionary<string, string[]> Errores) Validar(DatosRecurso entrada, bool alta)
    {
        var errores = new Dictionary<string, string[]>();
        var codigo = Texto(entrada.Codigo)?.ToUpperInvariant();
        var nombre = Texto(entrada.Nombre);
        var tipo = Texto(entrada.Tipo);
        var descripcion = Texto(entrada.Descripcion);
        var ubicacion = Texto(entrada.Ubicacion);

        if (codigo is null)
            Agregar(errores, "codigo", "Ingresa el código del recurso.");
        else if (codigo.Length > 20)
            Agregar(errores, "codigo", "El código admite hasta 20 caracteres.");
        else if (!codigo.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))
            Agregar(errores, "codigo", "Usa letras, números, guion, guion bajo o punto en el código.");

        if (nombre is null)
            Agregar(errores, "nombre", "Ingresa el nombre o título del recurso.");
        else if (nombre.Length > 150)
            Agregar(errores, "nombre", "El nombre admite hasta 150 caracteres.");

        if (tipo is null || !ValoresRecurso.Tipos.Contains(tipo))
            Agregar(errores, "tipo", "Selecciona Libro o Material didáctico.");
        if (descripcion?.Length > 400)
            Agregar(errores, "descripcion", "La descripción admite hasta 400 caracteres.");
        if (ubicacion?.Length > 100)
            Agregar(errores, "ubicacion", "La ubicación admite hasta 100 caracteres.");

        if (alta && entrada.Cantidad is null)
            Agregar(errores, "cantidad", "Indica la cantidad de ejemplares (0 o más).");
        else if (alta && entrada.Cantidad is < 0 or > MaximoEjemplaresPorOperacion)
            Agregar(errores, "cantidad", $"La cantidad debe ser un número entero entre 0 y {MaximoEjemplaresPorOperacion}.");

        DatosLibro? libro = null;
        DatosMaterial? material = null;
        if (tipo == "Libro")
        {
            if (entrada.MaterialDidactico is { IdMateria: not null } or { Formato.Length: > 0 } or { Nivel.Length: > 0 })
                Agregar(errores, "materialDidactico", "Un libro no lleva datos de material didáctico.");

            var autor = Texto(entrada.Libro?.Autor);
            var isbn = Texto(entrada.Libro?.Isbn);
            var editorial = Texto(entrada.Libro?.Editorial);
            var anio = entrada.Libro?.AnioPublicacion;
            if (autor is null)
                Agregar(errores, "libro.autor", "Ingresa el autor del libro.");
            else if (autor.Length > 150)
                Agregar(errores, "libro.autor", "El autor admite hasta 150 caracteres.");
            if (isbn?.Length > 20)
                Agregar(errores, "libro.isbn", "El ISBN admite hasta 20 caracteres.");
            else if (isbn is not null && !isbn.All(c => char.IsAsciiDigit(c) || c is '-' or 'X' or 'x' or ' '))
                Agregar(errores, "libro.isbn", "El ISBN solo admite dígitos, guiones y X.");
            if (editorial?.Length > 100)
                Agregar(errores, "libro.editorial", "La editorial admite hasta 100 caracteres.");
            if (anio is < 1450 || anio > DateTime.Today.Year + 1)
                Agregar(errores, "libro.anioPublicacion", $"El año de publicación debe estar entre 1450 y {DateTime.Today.Year + 1}.");
            libro = new DatosLibro(autor, isbn?.ToUpperInvariant(), editorial, anio);
        }
        else if (tipo == "MaterialDidactico")
        {
            if (entrada.Libro is { Autor.Length: > 0 } or { Isbn.Length: > 0 } or { Editorial.Length: > 0 } or { AnioPublicacion: not null })
                Agregar(errores, "libro", "Un material didáctico no lleva datos de libro.");

            var formato = Texto(entrada.MaterialDidactico?.Formato);
            var nivel = Texto(entrada.MaterialDidactico?.Nivel);
            var idMateria = entrada.MaterialDidactico?.IdMateria;
            if (idMateria is <= 0)
                Agregar(errores, "materialDidactico.idMateria", "Selecciona una materia válida.");
            if (formato?.Length > 50)
                Agregar(errores, "materialDidactico.formato", "El formato admite hasta 50 caracteres.");
            if (nivel is not null && !Niveles.Contains(nivel))
                Agregar(errores, "materialDidactico.nivel", "Selecciona Inicial, Primaria o Secundaria.");
            material = new DatosMaterial(idMateria, formato, nivel);
        }

        return errores.Count == 0
            ? (new RecursoValidado(codigo!, nombre!, tipo!, descripcion, ubicacion, libro, material), errores)
            : (null, errores);
    }

    public Task<ResultadoRecurso> RegistrarAsync(OperadorRecursos operador, DatosRecurso entrada, CancellationToken ct)
    {
        if (!operador.PuedeOperar)
            return Task.FromResult(ResultadoRecurso.SinPermiso());

        var (recurso, errores) = Validar(entrada, alta: true);
        if (recurso is null)
            return Task.FromResult(ResultadoRecurso.Invalido(errores));

        return datos.OperarAsync(async () =>
        {
            var conflicto = await ValidarReferenciasAsync(recurso, 0, ct);
            if (conflicto is not null)
                return conflicto;

            var codigos = await SiguientesCodigosAsync(recurso.Codigo, entrada.Cantidad ?? 0, ct);
            var id = await datos.CrearAsync(recurso, codigos, operador.IdUsuario!.Value, reloj.Ahora, ct);
            return ResultadoRecurso.Hecho(id, codigos.Count == 0
                ? "Recurso registrado sin ejemplares. Agrega ejemplares cuando lleguen al inventario."
                : $"Recurso registrado con {codigos.Count} {(codigos.Count == 1 ? "ejemplar" : "ejemplares")}.");
        }, ct);
    }

    public Task<ResultadoRecurso> ModificarAsync(OperadorRecursos operador, int idRecurso, DatosRecurso entrada, CancellationToken ct)
    {
        if (!operador.PuedeOperar)
            return Task.FromResult(ResultadoRecurso.SinPermiso());

        var (recurso, errores) = Validar(entrada with { Cantidad = null }, alta: false);
        if (recurso is null)
            return Task.FromResult(ResultadoRecurso.Invalido(errores));

        return datos.OperarAsync(async () =>
        {
            var actual = await datos.ActualAsync(idRecurso, ct);
            if (actual is null)
                return ResultadoRecurso.NoEncontrado("No se encontró el recurso.");
            if (actual.Datos.Tipo != recurso.Tipo)
                return ResultadoRecurso.Invalido("tipo",
                    "El tipo de un recurso registrado no se cambia. Registra un recurso nuevo con el tipo correcto.");

            var conflicto = await ValidarReferenciasAsync(recurso, idRecurso, ct);
            if (conflicto is not null)
                return conflicto;

            var cambios = Comparar(actual.Datos, recurso);
            if (cambios.Count == 0)
                return ResultadoRecurso.Hecho(idRecurso, "No había cambios para guardar.");

            await datos.ActualizarAsync(idRecurso, recurso, cambios, operador.IdUsuario!.Value, reloj.Ahora, ct);
            return ResultadoRecurso.Hecho(idRecurso, "Se guardaron los cambios del recurso.");
        }, ct);
    }

    public Task<ResultadoRecurso> CambiarEstadoAsync(OperadorRecursos operador, int idRecurso, CambioEstadoRecurso entrada,
        CancellationToken ct)
    {
        if (!operador.PuedeOperar)
            return Task.FromResult(ResultadoRecurso.SinPermiso());

        var motivo = Texto(entrada.Motivo);
        if (Texto(entrada.Estado) is not { } estado || !EstadosManuales.Contains(estado))
            return Task.FromResult(ResultadoRecurso.Invalido("estado", "Selecciona Disponible, En reparación, Dañado o Baja."));
        if (motivo?.Length > 400)
            return Task.FromResult(ResultadoRecurso.Invalido("motivo", "El motivo admite hasta 400 caracteres."));
        if (estado == "Baja" && motivo is null)
            return Task.FromResult(ResultadoRecurso.Invalido("motivo", "Indica el motivo de la baja."));

        return datos.OperarAsync(async () =>
        {
            var actual = await datos.ActualAsync(idRecurso, ct);
            if (actual is null)
                return ResultadoRecurso.NoEncontrado("No se encontró el recurso.");
            if (actual.Estado == estado)
                return ResultadoRecurso.Hecho(idRecurso, "El recurso ya tenía ese estado.");

            if (estado == "Baja")
            {
                var prestados = await datos.EjemplaresEnPrestamoAsync(idRecurso, ct);
                if (prestados > 0)
                    return ResultadoRecurso.Conflicto(
                        $"No se puede dar de baja: hay {prestados} {(prestados == 1 ? "ejemplar" : "ejemplares")} en préstamo. Registra la devolución primero.");
                var solicitudes = await datos.SolicitudesAbiertasAsync(idRecurso, ct);
                if (solicitudes > 0)
                    return ResultadoRecurso.Conflicto(
                        $"No se puede dar de baja: hay {solicitudes} {(solicitudes == 1 ? "solicitud pendiente o aprobada" : "solicitudes pendientes o aprobadas")} sin entregar.");
            }

            await datos.CambiarEstadoAsync(idRecurso, actual.Estado, estado, motivo, operador.IdUsuario!.Value, reloj.Ahora, ct);
            return ResultadoRecurso.Hecho(idRecurso, estado == "Baja"
                ? "El recurso quedó dado de baja. Se conserva su historial y ya no aparece en el catálogo."
                : actual.Estado == "Baja" ? "El recurso se reactivó." : "Se actualizó el estado del recurso.");
        }, ct);
    }

    public Task<ResultadoRecurso> AgregarEjemplaresAsync(OperadorRecursos operador, int idRecurso, NuevosEjemplares entrada,
        CancellationToken ct)
    {
        if (!operador.PuedeOperar)
            return Task.FromResult(ResultadoRecurso.SinPermiso());
        if (entrada.Cantidad is < 1 or > MaximoEjemplaresPorOperacion)
            return Task.FromResult(ResultadoRecurso.Invalido("cantidad",
                $"La cantidad debe ser un número entero entre 1 y {MaximoEjemplaresPorOperacion}."));

        return datos.OperarAsync(async () =>
        {
            var actual = await datos.ActualAsync(idRecurso, ct);
            if (actual is null)
                return ResultadoRecurso.NoEncontrado("No se encontró el recurso.");
            if (actual.Estado == "Baja")
                return ResultadoRecurso.Conflicto("El recurso está dado de baja. Reactívalo antes de agregar ejemplares.");

            var codigos = await SiguientesCodigosAsync(actual.Datos.Codigo, entrada.Cantidad, ct);
            var ids = await datos.AgregarEjemplaresAsync(idRecurso, codigos, operador.IdUsuario!.Value, reloj.Ahora, ct);
            return ResultadoRecurso.Hecho(idRecurso, ids.Count == 1
                ? $"Se agregó el ejemplar {codigos[0]}."
                : $"Se agregaron {ids.Count} ejemplares ({codigos[0]} a {codigos[^1]}).");
        }, ct);
    }

    public Task<ResultadoRecurso> CambiarEstadoEjemplarAsync(OperadorRecursos operador, int idRecurso, int idEjemplar,
        CambioEstadoRecurso entrada, CancellationToken ct)
    {
        if (!operador.PuedeOperar)
            return Task.FromResult(ResultadoRecurso.SinPermiso());

        var motivo = Texto(entrada.Motivo);
        if (Texto(entrada.Estado) is not { } estado || !EstadosEjemplarManuales.Contains(estado))
            return Task.FromResult(ResultadoRecurso.Invalido("estado",
                "Selecciona Disponible, En reparación, Dañado, Perdido o Baja. «Prestado» lo asignan los préstamos."));
        if (motivo?.Length > 400)
            return Task.FromResult(ResultadoRecurso.Invalido("motivo", "El motivo admite hasta 400 caracteres."));

        return datos.OperarAsync(async () =>
        {
            var ejemplar = await datos.EjemplarAsync(idRecurso, idEjemplar, ct);
            if (ejemplar is null)
                return ResultadoRecurso.NoEncontrado("No se encontró el ejemplar en este recurso.");
            if (ejemplar.EnPrestamo)
                return ResultadoRecurso.Conflicto(
                    $"El ejemplar {ejemplar.CodigoInventario} está en un préstamo en curso. Su estado cambia al registrar la devolución.");
            if (ejemplar.Estado == estado)
                return ResultadoRecurso.Hecho(idEjemplar, "El ejemplar ya tenía ese estado.");

            await datos.CambiarEstadoEjemplarAsync(idEjemplar, ejemplar.Estado, estado, motivo, operador.IdUsuario!.Value, reloj.Ahora, ct);
            return ResultadoRecurso.Hecho(idEjemplar, $"El ejemplar {ejemplar.CodigoInventario} quedó en estado {Etiqueta(estado)}.");
        }, ct);
    }

    private async Task<ResultadoRecurso?> ValidarReferenciasAsync(RecursoValidado recurso, int idRecurso, CancellationToken ct)
    {
        if (await datos.CodigoRegistradoAsync(recurso.Codigo, idRecurso, ct))
            return ResultadoRecurso.Invalido("codigo", $"El código {recurso.Codigo} ya está registrado en otro recurso.");
        if (recurso.Material?.IdMateria is int idMateria && !await datos.MateriaActivaAsync(idMateria, ct))
            return ResultadoRecurso.Invalido("materialDidactico.idMateria", "La materia seleccionada no existe o está inactiva.");
        return null;
    }

    /// <summary>Genera códigos de inventario «CODIGO-01», «CODIGO-02»… a partir del mayor sufijo ya registrado.</summary>
    private async Task<IReadOnlyList<string>> SiguientesCodigosAsync(string codigo, int cantidad, CancellationToken ct)
    {
        if (cantidad <= 0)
            return [];

        var prefijo = codigo + "-";
        var existentes = await datos.CodigosInventarioAsync(prefijo, ct);
        var mayor = existentes
            .Select(c => int.TryParse(c.AsSpan(prefijo.Length), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0)
            .DefaultIfEmpty(0).Max();
        var usados = existentes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var codigos = new List<string>(cantidad);
        for (var n = mayor + 1; codigos.Count < cantidad; n++)
        {
            var nuevo = prefijo + n.ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
            if (!usados.Contains(nuevo))
                codigos.Add(nuevo);
        }
        return codigos;
    }

    private static List<CampoModificado> Comparar(RecursoValidado antes, RecursoValidado despues)
    {
        var cambios = new List<CampoModificado>();
        void Si(string campo, object? a, object? b)
        {
            var x = a?.ToString();
            var y = b?.ToString();
            if (!string.Equals(x, y, StringComparison.Ordinal))
                cambios.Add(new(campo, x, y));
        }

        Si("codigo", antes.Codigo, despues.Codigo);
        Si("nombre", antes.Nombre, despues.Nombre);
        Si("descripcion", antes.Descripcion, despues.Descripcion);
        Si("ubicacion", antes.Ubicacion, despues.Ubicacion);
        Si("autor", antes.Libro?.Autor, despues.Libro?.Autor);
        Si("isbn", antes.Libro?.Isbn, despues.Libro?.Isbn);
        Si("editorial", antes.Libro?.Editorial, despues.Libro?.Editorial);
        Si("anioPublicacion", antes.Libro?.AnioPublicacion, despues.Libro?.AnioPublicacion);
        Si("idMateria", antes.Material?.IdMateria, despues.Material?.IdMateria);
        Si("formato", antes.Material?.Formato, despues.Material?.Formato);
        Si("nivel", antes.Material?.Nivel, despues.Material?.Nivel);
        return cambios;
    }

    public static string Etiqueta(string estado) => estado switch
    {
        "EnReparacion" => "En reparación",
        "Danado" => "Dañado",
        "MaterialDidactico" => "Material didáctico",
        _ => estado
    };

    private static string? Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static void Agregar(Dictionary<string, string[]> errores, string campo, string mensaje) =>
        errores[campo] = errores.TryGetValue(campo, out var previos) ? [.. previos, mensaje] : [mensaje];
}
