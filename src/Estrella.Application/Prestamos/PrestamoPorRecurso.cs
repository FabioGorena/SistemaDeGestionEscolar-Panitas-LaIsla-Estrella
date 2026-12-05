namespace Estrella.Application.Prestamos;

public sealed record PrestamoPorRecurso
{
    public int IdPrestamo { get; init; }
    public int IdRecurso { get; init; }
    public int IdPersona { get; init; }
    public required string Prestatario { get; init; }
    public required string Recurso { get; init; }
    public required string Estado { get; init; }
    public DateTime FechaPrestamo { get; init; }
    public DateTime FechaDevolucionPrevista { get; init; }
    public DateTime? FechaCierre { get; init; }
    public int Cantidad { get; init; }
    public int CantidadProcesada { get; init; }
    public int CantidadRecibida { get; init; }
}
