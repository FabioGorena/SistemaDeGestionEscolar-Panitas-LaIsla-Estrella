using Estrella.Application.Prestamos;
using Estrella.Infrastructure.Datos.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

internal sealed class PrestamosPersonalesSql(GestionEscolarContext db, ConexionEscolar conexion) : IPrestamosPersonales
{
    public Task<bool> PerteneceAsync(int idPrestamo, int idPersona, CancellationToken ct) =>
        conexion.ConsultarAsync(() => db.PrestamosDelPrestatario(idPersona).AnyAsync(p => p.IdPrestamo == idPrestamo, ct));
}

internal static class PrestamosDelPrestatarioSql
{
    public static IQueryable<Prestamo> PrestamosDelPrestatario(this GestionEscolarContext db, int? idPersona) =>
        db.Prestamo.AsNoTracking().Where(p => idPersona == null || p.IdPersonaPrestatario == idPersona);
}
