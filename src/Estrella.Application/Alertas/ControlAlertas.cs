using Estrella.Application.Consultas;
using Estrella.Application.Gestion;
using Estrella.Application.Recursos;

namespace Estrella.Application.Alertas;

public static class TiposAlerta
{
    public const string Devolucion = "AlertaDevolucion";
    public const string Proxima = "AlertaProximaDevolucion";
    public const string Vencimiento = "AlertaVencimiento";
    public const string Restriccion = "AlertaRestriccion";
    public const string Prestamo = "Prestamo";
    public const string EntidadRestriccion = "Restriccion";
    public static IReadOnlyList<string> Opciones { get; } = [Devolucion, Proxima, Vencimiento, Restriccion];
}

public static class EntregaAlerta
{
    public const string Sistema = "Sistema";
    public const string Pendiente = "Pendiente";
    public const string Enviada = "Enviada";
    public const string Fallida = "Fallida";
    public const string Leida = "Leida";

    public static IReadOnlyList<string> Canales { get; } = [Sistema, "Correo", "WhatsApp", "SMS"];
    public static IReadOnlyList<string> Estados { get; } = [Pendiente, Enviada, Fallida, Leida];

    public static bool PuedeReenviar(string canal, string estado) => canal == Sistema && estado == Fallida;
}

public sealed record OpcionesAlertas(int DiasPreaviso = 3);

public sealed record FiltroAvisos(bool NoLeidas = false, int Pagina = 1, int TamanoPagina = 12);
public sealed record FiltroAlertas(string? Estado = null, string? Canal = null, string? Tipo = null,
    DateOnly? Desde = null, DateOnly? Hasta = null, int Pagina = 1, int TamanoPagina = 12);

public sealed record AvisoPersonal(int IdNotificacion, string Tipo, string Asunto, string Mensaje, string Canal,
    string Estado, DateTime? FechaEnvio, DateTime FechaCreacion, int? IdPrestamoRelacionado);

public sealed record AlertaAdministrativa(int IdNotificacion, int IdPersonaDestino, string? Destinatario, string Tipo,
    string Asunto, string Mensaje, string Canal, string Estado, int Intentos, DateTime FechaCreacion,
    DateTime? FechaEnvio, string EntidadReferencia, int IdReferencia)
{
    public bool ReenvioDisponible => EntregaAlerta.PuedeReenviar(Canal, Estado);
}

public sealed record AvisosPersonales(Pagina<AvisoPersonal> Avisos, int NoLeidas);
public sealed record IndicadoresAlertas(int Pendientes, int Enviadas, int Fallidas, int Leidas);
public sealed record ListadoAlertas(Pagina<AlertaAdministrativa> Alertas, IndicadoresAlertas Indicadores);

public enum ResultadoAlerta { Correcto, NoEncontrada, Conflicto, SinProveedor, RestriccionNoVigente }
public sealed record GeneracionAlertas(ResultadoAlerta Resultado, int Generadas = 0);
public sealed record EstadoEnvio(string Estado, int Intentos, DateTime? FechaEnvio);
public sealed record ResultadoReenvio(ResultadoAlerta Resultado, EstadoEnvio? Envio = null);

public interface IAlertasEstrella
{
    Task<AvisosPersonales> PersonalesAsync(int idPersona, FiltroAvisos filtro, CancellationToken ct);
    Task<int> ContarNoLeidasAsync(int idPersona, CancellationToken ct);
    Task<ResultadoAlerta> MarcarLeidaAsync(int idPersona, int idNotificacion, CancellationToken ct);
    Task<int> MarcarLeidasAsync(int idPersona, CancellationToken ct);
    Task<ListadoAlertas> AdministrativasAsync(FiltroAlertas filtro, CancellationToken ct);
    Task<ResultadoReenvio> ReenviarAsync(int idNotificacion, DateTime ahora, CancellationToken ct);
    Task<GeneracionAlertas> GenerarPrestamosAsync(int? idPrestamo, DateTime ahora, DateTime horizonte, CancellationToken ct);
    Task<GeneracionAlertas> GenerarRestriccionAsync(int idRestriccion, DateTime ahora, CancellationToken ct);
}

public sealed class ControlAlertas(IAlertasEstrella datos, RelojEscolar reloj, OpcionesAlertas opciones)
{
    public int DiasPreaviso => opciones.DiasPreaviso;

    public static Dictionary<string, string[]> Validar(FiltroAvisos filtro) =>
        ReglasConsulta.Validar(null, null, filtro.Pagina, filtro.TamanoPagina);

    public static Dictionary<string, string[]> Validar(FiltroAlertas filtro)
    {
        var errores = ReglasConsulta.Validar(filtro.Desde, filtro.Hasta, filtro.Pagina, filtro.TamanoPagina);
        if (filtro.Estado is { Length: > 0 } && !EntregaAlerta.Estados.Contains(filtro.Estado))
            errores["estado"] = ["Selecciona un estado de alerta."];
        if (filtro.Canal is { Length: > 0 } && !EntregaAlerta.Canales.Contains(filtro.Canal))
            errores["canal"] = ["Selecciona un canal de entrega."];
        if (filtro.Tipo is { Length: > 0 } && !TiposAlerta.Opciones.Contains(filtro.Tipo))
            errores["tipo"] = ["Selecciona un tipo de alerta de biblioteca."];
        return errores;
    }

    public Task<AvisosPersonales> PersonalesAsync(int idPersona, FiltroAvisos filtro, CancellationToken ct) =>
        datos.PersonalesAsync(idPersona, filtro, ct);

    public Task<int> ContarNoLeidasAsync(int idPersona, CancellationToken ct) =>
        datos.ContarNoLeidasAsync(idPersona, ct);

    public Task<ResultadoAlerta> MarcarLeidaAsync(int idPersona, int idNotificacion, CancellationToken ct) =>
        datos.MarcarLeidaAsync(idPersona, idNotificacion, ct);

    public Task<int> MarcarLeidasAsync(int idPersona, CancellationToken ct) =>
        datos.MarcarLeidasAsync(idPersona, ct);

    public Task<ListadoAlertas> AdministrativasAsync(FiltroAlertas filtro, CancellationToken ct) =>
        datos.AdministrativasAsync(filtro, ct);

    public Task<ResultadoReenvio> ReenviarAsync(int idNotificacion, CancellationToken ct) =>
        datos.ReenviarAsync(idNotificacion, reloj.Ahora, ct);

    public Task<GeneracionAlertas> GenerarPrestamosAsync(int? idPrestamo, CancellationToken ct)
    {
        var ahora = reloj.Ahora;
        return datos.GenerarPrestamosAsync(idPrestamo, ahora, ahora.AddDays(DiasPreaviso), ct);
    }

    public Task<GeneracionAlertas> GenerarRestriccionAsync(int idRestriccion, CancellationToken ct) =>
        datos.GenerarRestriccionAsync(idRestriccion, reloj.Ahora, ct);
}
