namespace SistemaDeGestionEscolar.Servicios.Comun;

/// <summary>Fuente única de fecha y hora del negocio (permite simular el reloj para demostraciones).</summary>
public interface IReloj
{
    DateTime Ahora { get; }
    DateOnly Hoy { get; }
    bool EsSimulado { get; }
}

/// <summary>
/// Usa <c>Reloj:FechaHoraSimulada</c> si está configurada (por ejemplo 2026-11-30T08:00:00);
/// si está vacía usa DateTime.Now. La hora se trunca a segundos (columnas datetime2(0)).
/// </summary>
public class Reloj : IReloj
{
    private readonly DateTime? _simulada;

    public Reloj(IConfiguration configuracion)
    {
        var texto = configuracion["Reloj:FechaHoraSimulada"];
        if (!string.IsNullOrWhiteSpace(texto))
        {
            if (!DateTime.TryParse(texto, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var valor))
                throw new InvalidOperationException($"Reloj:FechaHoraSimulada no es una fecha válida: '{texto}'.");
            _simulada = Truncar(valor);
        }
    }

    public DateTime Ahora => _simulada ?? Truncar(DateTime.Now);

    public DateOnly Hoy => DateOnly.FromDateTime(Ahora);

    public bool EsSimulado => _simulada.HasValue;

    private static DateTime Truncar(DateTime valor) => new(valor.Ticks - valor.Ticks % TimeSpan.TicksPerSecond);
}
