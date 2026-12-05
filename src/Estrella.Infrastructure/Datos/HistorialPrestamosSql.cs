using Estrella.Application.Prestamos;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

public static class HistorialPrestamosSql
{
    public static IQueryable<PrestamoPorRecurso> PorRecurso(this GestionEscolarContext db)
    {
        var devoluciones = from detalle in db.DetalleDevolucion.AsNoTracking()
                           join devolucion in db.Devolucion on detalle.IdDevolucion equals devolucion.IdDevolucion
                           join prestado in db.DetallePrestamo on detalle.IdDetallePrestamo equals prestado.IdDetallePrestamo
                           join ejemplar in db.Ejemplar on prestado.IdEjemplar equals ejemplar.IdEjemplar
                           where devolucion.IdPrestamo == prestado.IdPrestamo
                           group detalle by new { prestado.IdPrestamo, ejemplar.IdRecurso } into grupo
                           select new
                           {
                               grupo.Key.IdPrestamo,
                               grupo.Key.IdRecurso,
                               Procesada = (int?)grupo.Count(),
                               Recibida = (int?)grupo.Count(d => d.Resultado != "Perdido")
                           };

        return from prestamo in db.VwHistorialPrestamos.AsNoTracking()
               join devolucion in devoluciones on new { prestamo.IdPrestamo, prestamo.IdRecurso }
                   equals new { devolucion.IdPrestamo, devolucion.IdRecurso } into resultados
               from devolucion in resultados.DefaultIfEmpty()
               select new PrestamoPorRecurso
               {
                   IdPrestamo = prestamo.IdPrestamo,
                   IdRecurso = prestamo.IdRecurso,
                   IdPersona = prestamo.IdPersona,
                   Prestatario = prestamo.Prestatario,
                   Recurso = prestamo.Recurso,
                   Estado = prestamo.Estado,
                   FechaPrestamo = prestamo.FechaPrestamo,
                   FechaDevolucionPrevista = prestamo.FechaDevolucionPrevista,
                   FechaCierre = prestamo.FechaCierre,
                   Cantidad = prestamo.Cantidad ?? 0,
                   CantidadProcesada = devolucion.Procesada ?? 0,
                   CantidadRecibida = devolucion.Recibida ?? 0
               };
    }
}
