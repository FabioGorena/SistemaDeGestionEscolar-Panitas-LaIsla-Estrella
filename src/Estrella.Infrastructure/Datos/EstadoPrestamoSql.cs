using Estrella.Infrastructure.Datos.Entidades;

namespace Estrella.Infrastructure.Datos;

internal static class EstadoPrestamoSql
{
    public static IQueryable<DetallePrestamo> Pendientes(this GestionEscolarContext db) =>
        db.DetallePrestamo.Where(d => d.DetalleDevolucion == null
            || d.DetalleDevolucion.IdDevolucionNavigation.IdPrestamo != d.IdPrestamo);
}
