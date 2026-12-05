namespace Estrella.Application.Gestion;

public interface IGestionAcademica
{
    Task<int?> ObtenerAnioVigenteAsync(CancellationToken ct);
}
