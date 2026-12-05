namespace Estrella.Application.Gestion;

public sealed class RelojEscolar(TimeProvider reloj)
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/La_Paz");

    public DateTime Ahora
    {
        get
        {
            var local = TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), Zona).DateTime;
            return local.AddTicks(-(local.Ticks % TimeSpan.TicksPerSecond));
        }
    }
}
