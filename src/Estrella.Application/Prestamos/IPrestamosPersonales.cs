namespace Estrella.Application.Prestamos;

public interface IPrestamosPersonales
{
    Task<bool> PerteneceAsync(int idPrestamo, int idPersona, CancellationToken ct);
}
