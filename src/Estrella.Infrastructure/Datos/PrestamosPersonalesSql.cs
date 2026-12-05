using Estrella.Application.Prestamos;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

internal sealed class PrestamosPersonalesSql(GestionEscolarContext db, ConexionEscolar conexion) : IPrestamosPersonales
{
    public Task<bool> PerteneceAsync(int idPrestamo, int idPersona, CancellationToken ct) =>
        conexion.ConsultarAsync(() => db.Prestamo.AsNoTracking()
            .AnyAsync(p => p.IdPrestamo == idPrestamo && p.IdPersonaPrestatario == idPersona, ct));
}
