using Estrella.Application.Acceso;
using Estrella.Application.Alertas;
using Estrella.Application.Gestion;
using Estrella.Application.Recursos;

namespace Estrella.Application.Biblioteca;

public sealed record OperadorBiblioteca(int? IdPersona, string? Rol)
{
    public bool PuedeOperar => IdPersona > 0 && Rol == RolesEstrella.Bibliotecario;
    public bool PuedeConsultar => PuedeOperar || (IdPersona > 0 && Rol == RolesEstrella.Director);
}

public sealed record UnidadPrestada(int Id, string Codigo, string Recurso, int? IdIncidencia,
    string? Resultado, string? Observaciones);
public sealed record PrestamoBiblioteca(int Id, int IdPersona, string Prestatario, DateTime FechaPrestamo,
    DateTime FechaPrevista, string Estado, IReadOnlyList<UnidadPrestada> Unidades)
{
    public bool AdmiteDevolucion => Estado is "Prestado" or "Vencido" or "DevueltoParcial";
}
public sealed record OpcionPrestamo(int Id, string Prestatario, string Estado, bool ConPerdida);
public sealed record OpcionPersona(int Id, string Nombre);
public sealed record DatosReglaMulta(string Nombre, string Causa, string Tipo, int? Dias);
public sealed record Recepcion(int Id, string? Resultado, string? Observaciones);
public sealed record ReglaMulta(int Id, string Nombre, string Causa, string Tipo, int? Dias, DateTime Desde, bool Activa)
{
    public bool Vigente(DateTime ahora) => Activa && Desde <= ahora;
}
public sealed record NuevaRestriccion(int IdPersona, ReglaMulta Regla, string Motivo, DateTime Inicio, DateTime? Fin);
public sealed record PrestamoVencido(int Id, int IdPersona);
public sealed record RetrasoRegistrado(int Id, bool Vinculado);
public sealed record RestriccionPorUnidad(int IdDetallePrestamo, NuevaRestriccion Restriccion);
public sealed record ImpedimentoPrestamo(int Id, string Regla, string Motivo, DateTime? Fin);
public sealed record RestriccionBiblioteca(int Id, string Persona, string Regla, string Tipo, string Motivo,
    DateTime Inicio, DateTime? Fin, string Estado, int? IdPrestamo, string? Codigo, string? Resultado, string? Observaciones, string Causa)
{
    public int? PrestamoRelacionado => IdPrestamo ??
        (Causa == "Retraso" ? ControlBiblioteca.PrestamoVencidoDeMotivo(Motivo) : null);

    public bool Activa(DateTime ahora) => Estado == "Vigente" && Inicio <= ahora && (Fin is null || Fin > ahora);
}
public sealed record ResultadoBiblioteca(string? Error = null, IReadOnlyList<int>? Restricciones = null, bool AvisoPendiente = false);

public interface IDatosBiblioteca
{
    Task<ResultadoBiblioteca> OperarAsync(Func<Task<ResultadoBiblioteca>> operacion, CancellationToken ct);
    Task<IReadOnlyList<OpcionPrestamo>> PrestamosAsync(bool soloIncidencias, CancellationToken ct);
    Task<IReadOnlyList<OpcionPersona>> PersonasAsync(CancellationToken ct);
    Task<ReglaMulta?> ReglaAsync(int id, CancellationToken ct);
    Task<bool> ReglaAplicadaAsync(int id, CancellationToken ct);
    Task ActualizarReglaAsync(ReglaMulta regla, CancellationToken ct);
    Task<PrestamoBiblioteca?> PrestamoAsync(int id, CancellationToken ct);
    Task<Pagina<ReglaMulta>> ReglasAsync(int pagina, CancellationToken ct);
    Task<IReadOnlyList<ReglaMulta>> ReglasActivasAsync(string causa, CancellationToken ct);
    Task<Pagina<RestriccionBiblioteca>> RestriccionesAsync(int pagina, int? persona, string? estado,
        DateTime ahora, CancellationToken ct);
    Task<bool> PersonalBibliotecaAsync(int id, CancellationToken ct);
    Task<bool> NombreRegistradoAsync(string nombre, int excluirId, CancellationToken ct);
    Task<RetrasoRegistrado?> BuscarRetrasoAsync(int idPrestamo, int idPersona, CancellationToken ct);
    Task<IReadOnlyList<PrestamoVencido>> VencidosSinRestriccionAsync(DateTime ahora, CancellationToken ct);
    Task<IReadOnlyList<int>> RegistrarRetrasosAsync(IReadOnlyList<NuevaRestriccion> restricciones, CancellationToken ct);
    Task<IReadOnlyList<int>> ReglasAplicadasAsync(int idIncidencia, CancellationToken ct);
    Task RegistrarReglaAsync(ReglaMulta regla, CancellationToken ct);
    Task<IReadOnlyList<ImpedimentoPrestamo>> ImpedimentosPrestamoAsync(int idPersona, DateTime ahora, CancellationToken ct);
    Task<IReadOnlyList<int>> RegistrarResultadosAsync(int idPrestamo, int idPersonal, DateTime ahora,
        IReadOnlyList<Recepcion> unidades, bool cerrar, bool soloPerdidas,
        IReadOnlyList<RestriccionPorUnidad> restricciones, int? vincularRetraso, CancellationToken ct);
    Task<int> RegistrarRestriccionAsync(int idIncidencia, NuevaRestriccion restriccion, CancellationToken ct);
    Task<bool> FinalizarAsync(int id, DateTime ahora, CancellationToken ct);
}

public sealed class ControlBiblioteca(IDatosBiblioteca datos, RelojEscolar reloj, ControlAlertas alertas)
{
    public static IReadOnlyList<string> Causas { get; } = Array.AsReadOnly(new[] { "Retraso", "Dano", "Perdida" });
    public static IReadOnlyList<string> Tipos { get; } = Array.AsReadOnly(new[]
        { "SuspensionPrestamo", "LimiteCantidad", "ReposicionObligatoria" });
    public DateTime Ahora => reloj.Ahora;

    public Task<IReadOnlyList<OpcionPrestamo>> PrestamosAsync(OperadorBiblioteca operador, bool soloIncidencias, CancellationToken ct)
    {
        ExigirOperacion(operador);
        return datos.PrestamosAsync(soloIncidencias, ct);
    }

    public Task<IReadOnlyList<OpcionPersona>> PersonasAsync(OperadorBiblioteca operador, CancellationToken ct)
    {
        ExigirConsulta(operador);
        return datos.PersonasAsync(ct);
    }

    public Task<ReglaMulta?> ReglaAsync(OperadorBiblioteca operador, int id, CancellationToken ct)
    {
        ExigirOperacion(operador);
        return datos.ReglaAsync(id, ct);
    }

    public Task<IReadOnlyList<ImpedimentoPrestamo>> ImpedimentosPrestamoAsync(OperadorBiblioteca operador,
        int idPersona, CancellationToken ct)
    {
        ExigirConsulta(operador);
        return datos.ImpedimentosPrestamoAsync(idPersona, Ahora, ct);
    }

    public Task<PrestamoBiblioteca?> BuscarAsync(OperadorBiblioteca operador, int id, CancellationToken ct)
    {
        ExigirConsulta(operador);
        return datos.PrestamoAsync(id, ct);
    }

    public Task<Pagina<ReglaMulta>> ReglasAsync(OperadorBiblioteca operador, int pagina, CancellationToken ct)
    {
        ExigirConsulta(operador);
        return datos.ReglasAsync(pagina, ct);
    }

    public Task<Pagina<RestriccionBiblioteca>> RestriccionesAsync(OperadorBiblioteca operador, int pagina,
        int? persona, string? estado, CancellationToken ct)
    {
        ExigirConsulta(operador);
        return datos.RestriccionesAsync(pagina, persona, estado, Ahora, ct);
    }

    public async Task<IReadOnlyList<ReglaMulta>> CompatiblesAsync(OperadorBiblioteca operador,
        UnidadPrestada? unidad, CancellationToken ct)
    {
        ExigirOperacion(operador);
        var causa = CausaDe(unidad?.Resultado);
        if (causa is null || unidad?.IdIncidencia is not int incidencia)
            return [];
        var ahora = Ahora;
        var aplicadas = await datos.ReglasAplicadasAsync(incidencia, ct);
        return (await datos.ReglasActivasAsync(causa, ct))
            .Where(r => r.Vigente(ahora) && r.Tipo != "LimiteCantidad" && !aplicadas.Contains(r.Id)).ToArray();
    }

    public Task<ResultadoBiblioteca> GuardarReglaAsync(OperadorBiblioteca operador, int? id, DatosReglaMulta entrada,
        CancellationToken ct) => OperarAsync(operador, async () =>
    {
        var previa = id is int existente ? await datos.ReglaAsync(existente, ct) : null;
        if (id is not null && previa is null)
            return new("No se encontró la regla que quieres editar.");

        var nombre = entrada.Nombre.Trim();
        var ahora = Ahora;
        if (nombre.Length is 0 or > 100 || !Causas.Contains(entrada.Causa) || !Tipos.Contains(entrada.Tipo)
            || !CabeDuracion(ahora, entrada.Dias))
            return new("Revisa el nombre, la causa, el tipo y la duración de la regla.");
        if (previa is not null && previa.Causa != entrada.Causa && await datos.ReglaAplicadaAsync(previa.Id, ct))
            return new("La causa de una regla que ya se aplicó conserva su valor para mantener el historial. Puedes crear una regla para otra causa.");

        var regla = new ReglaMulta(previa?.Id ?? 0, nombre, entrada.Causa, entrada.Tipo, entrada.Dias,
            previa?.Desde ?? ahora, previa?.Activa ?? true);
        if (await datos.NombreRegistradoAsync(nombre, regla.Id, ct))
            return new("Ya existe una regla con ese nombre.");
        var error = await ValidarReglaAutomaticaAsync(regla, ct);
        if (error is not null)
            return new(error);

        if (previa is null)
            await datos.RegistrarReglaAsync(regla, ct);
        else
            await datos.ActualizarReglaAsync(regla, ct);
        return new();
    }, ct);

    public Task<ResultadoBiblioteca> CambiarEstadoReglaAsync(OperadorBiblioteca operador, int id, bool activa,
        CancellationToken ct) => OperarAsync(operador, async () =>
    {
        var previa = await datos.ReglaAsync(id, ct);
        if (previa is null)
            return new("No se encontró la regla.");
        if (previa.Activa == activa)
            return new();

        var regla = previa with { Activa = activa, Desde = activa ? Ahora : previa.Desde };
        var error = await ValidarReglaAutomaticaAsync(regla, ct);
        if (error is not null)
            return new(error);

        await datos.ActualizarReglaAsync(regla, ct);
        return new();
    }, ct);

    private async Task<string?> ValidarReglaAutomaticaAsync(ReglaMulta regla, CancellationToken ct)
    {
        if (!regla.Activa || regla.Causa != "Retraso")
            return null;
        if (regla.Tipo == "LimiteCantidad")
            return "Selecciona un tipo operativo para la regla automática de retraso.";
        if ((await datos.ReglasActivasAsync(regla.Causa, ct)).Any(r => r.Id != regla.Id && r.Tipo != "LimiteCantidad"))
            return $"Ya existe una regla automática activa de {EtiquetaCausa(regla.Causa)}. Inactívala antes de activar otra.";

        return null;
    }

    public Task<ResultadoBiblioteca> DevolverAsync(OperadorBiblioteca operador, int idPrestamo,
        IReadOnlyList<Recepcion> entradas, CancellationToken ct) =>
        RegistrarResultadosAsync(operador, idPrestamo, entradas, soloPerdidas: false, ct);

    public Task<ResultadoBiblioteca> ReportarPerdidasAsync(OperadorBiblioteca operador, int idPrestamo,
        IReadOnlyList<Recepcion> entradas, CancellationToken ct) =>
        RegistrarResultadosAsync(operador, idPrestamo, entradas, soloPerdidas: true, ct);

    private Task<ResultadoBiblioteca> RegistrarResultadosAsync(OperadorBiblioteca operador, int idPrestamo,
        IReadOnlyList<Recepcion> entradas, bool soloPerdidas, CancellationToken ct) => OperarAsync(operador, async () =>
    {
        var ahora = Ahora;
        var prestamo = await datos.PrestamoAsync(idPrestamo, ct);
        if (prestamo is null || !prestamo.AdmiteDevolucion || ahora < prestamo.FechaPrestamo)
            return new("Este préstamo no admite más registros en este momento.");

        var seleccion = entradas.Where(e => !string.IsNullOrEmpty(e.Resultado)).ToArray();
        if (seleccion.Length == 0)
            return new(soloPerdidas ? "Selecciona al menos un ejemplar perdido o robado."
                : "Indica el estado de al menos un ejemplar recibido.");
        if (seleccion.Any(u => soloPerdidas ? u.Resultado is not ("Perdido" or "Robado")
                                            : u.Resultado is not ("Bueno" or "Danado")))
            return new("Usa la recepción para ejemplares entregados y el reporte de pérdida o robo para los que faltan.");

        var pendientes = prestamo.Unidades.Where(u => u.IdIncidencia is null).ToDictionary(u => u.Id);
        if (seleccion.Select(u => u.Id).Distinct().Count() != seleccion.Length ||
            seleccion.Any(u => !pendientes.ContainsKey(u.Id)))
            return new("Uno o más ejemplares ya se procesaron o no pertenecen a este préstamo.");

        var unidades = seleccion.Select(e => e.Resultado == "Robado"
            ? e with { Resultado = "Perdido", Observaciones = ("Robo reportado. " + e.Observaciones?.Trim()).TrimEnd() }
            : e with { Observaciones = e.Observaciones?.Trim() }).ToArray();
        if (unidades.Any(u => u.Observaciones?.Length > 300))
            return new("La observación admite hasta 300 caracteres, incluido el texto de robo.");

        var restricciones = new List<RestriccionPorUnidad>();
        var danados = unidades.Where(u => u.Resultado == "Danado").ToArray();
        if (danados.Length > 0)
        {
            var (regla, error) = await ResolverReglaAutomaticaAsync("Dano", ahora, ct);
            if (regla is null)
                return new(error);
            foreach (var unidad in danados)
                restricciones.Add(new(unidad.Id, Preparar(prestamo.IdPersona, regla,
                    $"Daño del ejemplar {pendientes[unidad.Id].Codigo} del préstamo #{idPrestamo}.", ahora)));
        }

        int? vincularRetraso = null;
        if (!soloPerdidas && ahora > prestamo.FechaPrevista)
        {
            var existente = await datos.BuscarRetrasoAsync(idPrestamo, prestamo.IdPersona, ct);
            if (existente is null)
            {
                var (regla, error) = await ResolverReglaAutomaticaAsync("Retraso", ahora, ct);
                if (regla is null)
                    return new(error);
                restricciones.Add(new(unidades.Min(u => u.Id), Preparar(prestamo.IdPersona, regla,
                    MotivoVencimiento(idPrestamo), ahora)));
            }
            else if (!existente.Vinculado)
            {
                vincularRetraso = existente.Id;
            }
        }

        var ids = await datos.RegistrarResultadosAsync(idPrestamo, operador.IdPersona!.Value, ahora, unidades,
            pendientes.Count == unidades.Length, soloPerdidas, restricciones, vincularRetraso, ct);
        return new(Restricciones: ids);
    }, ct);

    public async Task<ResultadoBiblioteca> AplicarVencimientosAsync(CancellationToken ct)
    {
        var resultado = await datos.OperarAsync(async () =>
        {
            var ahora = Ahora;
            var prestamos = await datos.VencidosSinRestriccionAsync(ahora, ct);
            if (prestamos.Count == 0)
                return new ResultadoBiblioteca();

            var (regla, error) = await ResolverReglaAutomaticaAsync("Retraso", ahora, ct);
            if (regla is null)
                return new ResultadoBiblioteca(error);

            var nuevas = prestamos.Select(p => Preparar(p.IdPersona, regla, MotivoVencimiento(p.Id), ahora)).ToArray();
            return new ResultadoBiblioteca(Restricciones: await datos.RegistrarRetrasosAsync(nuevas, ct));
        }, ct);
        return await PublicarAvisosAsync(resultado, ct);
    }

    public const string PrefijoVencimiento = "Préstamo #";
    public const string SufijoVencimiento = " vencido. Restricción automática por retraso.";

    private static string MotivoVencimiento(int id) =>
        PrefijoVencimiento + id.ToString(System.Globalization.CultureInfo.InvariantCulture) + SufijoVencimiento;

    public static int? PrestamoVencidoDeMotivo(string motivo) =>
        motivo.StartsWith(PrefijoVencimiento, StringComparison.Ordinal) &&
        motivo.EndsWith(SufijoVencimiento, StringComparison.Ordinal) &&
        int.TryParse(motivo.AsSpan(PrefijoVencimiento.Length,
            motivo.Length - PrefijoVencimiento.Length - SufijoVencimiento.Length), out var id) &&
        id > 0 && motivo == MotivoVencimiento(id) ? id : null;

    private async Task<(ReglaMulta? Regla, string? Error)> ResolverReglaAutomaticaAsync(string causa,
        DateTime ahora, CancellationToken ct)
    {
        var reglas = (await datos.ReglasActivasAsync(causa, ct))
            .Where(r => r.Vigente(ahora) && r.Tipo != "LimiteCantidad").ToArray();
        if (causa == "Dano" && reglas.Length > 1)
        {
            var ultimaActivacion = reglas.Max(r => r.Desde);
            reglas = reglas.Where(r => r.Desde == ultimaActivacion).ToArray();
        }

        var etiqueta = EtiquetaCausa(causa);
        if (reglas.Length != 1)
            return (null, reglas.Length == 0
                ? $"Falta una regla vigente y operativa de {etiqueta}. No se aplicó la restricción."
                : $"Hay varias reglas vigentes de {etiqueta}. Deja una sola activa antes de aplicar la restricción.");
        if (!CabeDuracion(ahora, reglas[0].Dias))
            return (null, $"Revisa la duración de la regla de {etiqueta} antes de aplicar la restricción.");
        return (reglas[0], null);
    }

    private static string EtiquetaCausa(string causa) => causa == "Dano" ? "daño" : "retraso";

    public Task<ResultadoBiblioteca> AplicarAsync(OperadorBiblioteca operador, int idPrestamo,
        int idIncidencia, int idRegla, string? motivo, CancellationToken ct) => OperarAsync(operador, async () =>
    {
        motivo = motivo?.Trim();
        if (string.IsNullOrEmpty(motivo) || motivo.Length > 300)
            return new("Escribe un motivo concreto de hasta 300 caracteres.");
        var prestamo = await datos.PrestamoAsync(idPrestamo, ct);
        var unidad = prestamo?.Unidades.SingleOrDefault(u => u.IdIncidencia == idIncidencia);
        if (prestamo is null || unidad is null)
            return new("La incidencia no pertenece al préstamo indicado.");
        if ((await datos.ReglasAplicadasAsync(idIncidencia, ct)).Contains(idRegla))
            return new("Esta regla ya se aplicó a la incidencia.");
        var regla = (await CompatiblesAsync(operador, unidad, ct)).SingleOrDefault(r => r.Id == idRegla);
        var ahora = Ahora;
        if (regla is null || !CabeDuracion(ahora, regla.Dias))
            return new("Selecciona una regla vigente y compatible con la incidencia.");
        var id = await datos.RegistrarRestriccionAsync(idIncidencia, Preparar(prestamo.IdPersona, regla, motivo, ahora), ct);
        return new(Restricciones: [id]);
    }, ct);

    public Task<ResultadoBiblioteca> FinalizarAsync(OperadorBiblioteca operador, int id, CancellationToken ct) =>
        OperarAsync(operador, async () => await datos.FinalizarAsync(id, Ahora, ct)
            ? new() : new("No se encontró una restricción en estado Vigente con ese identificador."), ct);

    private async Task<ResultadoBiblioteca> OperarAsync(OperadorBiblioteca operador,
        Func<Task<ResultadoBiblioteca>> operacion, CancellationToken ct)
    {
        ExigirOperacion(operador);
        var resultado = await datos.OperarAsync(async () => await datos.PersonalBibliotecaAsync(operador.IdPersona!.Value, ct)
            ? await operacion() : new("La sesión no corresponde a personal activo de Biblioteca."), ct);
        return await PublicarAvisosAsync(resultado, ct);
    }

    private async Task<ResultadoBiblioteca> PublicarAvisosAsync(ResultadoBiblioteca resultado, CancellationToken ct)
    {
        if (resultado.Restricciones is not { Count: > 0 } ids)
            return resultado;

        // CU07 abre su propia transacción y publica después de confirmar las restricciones.
        var pendiente = false;
        foreach (var id in ids)
        {
            try
            {
                var aviso = await alertas.GenerarRestriccionAsync(id, ct);
                pendiente |= aviso.Resultado != ResultadoAlerta.Correcto;
            }
            catch (DatosNoDisponiblesException)
            {
                pendiente = true;
            }
        }
        return resultado with { AvisoPendiente = pendiente };
    }

    private static string? CausaDe(string? resultado) => resultado switch
    {
        "Danado" => "Dano",
        "Perdido" => "Perdida",
        _ => null
    };

    private static bool CabeDuracion(DateTime inicio, int? dias) =>
        dias is null || (dias > 0 && dias <= (DateTime.MaxValue - inicio).Days);

    private static NuevaRestriccion Preparar(int persona, ReglaMulta regla, string motivo, DateTime ahora) =>
        new(persona, regla, motivo, ahora, regla.Dias is int dias ? ahora.AddDays(dias) : null);

    private static void ExigirConsulta(OperadorBiblioteca operador)
    {
        if (!operador.PuedeConsultar)
            throw new UnauthorizedAccessException();
    }

    private static void ExigirOperacion(OperadorBiblioteca operador)
    {
        if (!operador.PuedeOperar)
            throw new UnauthorizedAccessException();
    }
}
