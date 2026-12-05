using Estrella.Application.Consultas;
using Estrella.Application.Prestamos;
using Estrella.Application.Recursos;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

internal sealed class LecturaHistorialSql(GestionEscolarContext db, ConexionEscolar conexion) : ILecturaHistorial
{
    public Task<ListadoHistorial> ListarAsync(FiltroHistorial filtro, int? idPersona, DateTime ahora, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var filas = Filas(Cabeceras(idPersona, ahora));
            if (filtro.Rango.Inicio is { } inicio)
                filas = filas.Where(f => f.Prestamo.FechaPrestamo >= inicio);
            if (filtro.Rango.FinExclusivo is { } fin)
                filas = filas.Where(f => f.Prestamo.FechaPrestamo < fin);
            if (filtro.IdRecurso is { } idRecurso)
                filas = filas.Where(f => f.IdRecurso == idRecurso);
            if (filtro.Rol is { Length: > 0 } rol)
                filas = rol == ReglasConsulta.SinDato ? filas.Where(f => f.Prestamo.Rol == null)
                    : filas.Where(f => f.Prestamo.Rol == rol);
            if (filtro.Q is { Length: > 0 } texto)
            {
                var id = ConsultaHistorial.IdentificarPrestamo(texto);
                filas = filas.Where(f => f.Prestamo.IdPrestamo == id ||
                    (f.Prestamo.Prestatario != null && f.Prestamo.Prestatario.Contains(texto)) ||
                    (f.Recurso != null && f.Recurso.Contains(texto)) ||
                    (f.CodigoRecurso != null && f.CodigoRecurso.Contains(texto)));
            }

            var operaciones = filas.Select(f => new { f.Prestamo.IdPrestamo, f.Prestamo.UnidadesPrestadas,
                f.Prestamo.UnidadesPendientes, f.Prestamo.EstaVencido }).Distinct();
            var indicadores = await operaciones.GroupBy(_ => 1).Select(g => new IndicadoresHistorial(
                g.Count(p => p.UnidadesPendientes > 0 && !p.EstaVencido),
                g.Count(p => p.UnidadesPrestadas > 0 && p.UnidadesPendientes == 0),
                g.Count(p => p.EstaVencido))).FirstOrDefaultAsync(ct) ?? new(0, 0, 0);

            filas = filtro.Estado switch
            {
                EstadosHistorial.Activo => filas.Where(f => f.Prestamo.UnidadesPendientes > 0 && !f.Prestamo.EstaVencido),
                EstadosHistorial.Devuelto => filas.Where(f => f.Prestamo.UnidadesPrestadas > 0 && f.Prestamo.UnidadesPendientes == 0),
                EstadosHistorial.Vencido => filas.Where(f => f.Prestamo.EstaVencido),
                EstadosHistorial.Parcial => filas.Where(f => f.Prestamo.UnidadesPendientes > 0
                    && f.Prestamo.UnidadesPendientes < f.Prestamo.UnidadesPrestadas),
                EstadosHistorial.Incidencia => filas.Where(f => f.Prestamo.TieneIncidencia),
                _ => filas
            };

            var total = await filas.CountAsync(ct);
            var lista = await filas.OrderByDescending(f => f.Prestamo.FechaPrestamo)
                .ThenByDescending(f => f.Prestamo.IdPrestamo).ThenBy(f => f.IdRecurso)
                .Skip((filtro.Pagina - 1) * filtro.TamanoPagina).Take(filtro.TamanoPagina).ToListAsync(ct);
            var roles = idPersona is null
                ? await db.Rol.AsNoTracking().OrderBy(r => r.Nombre).Select(r => r.Nombre).ToListAsync(ct) : [];
            return new ListadoHistorial(new Pagina<FilaHistorial>(lista, filtro.Pagina, filtro.TamanoPagina, total), indicadores, roles);
        });

    public Task<DetalleHistorial?> DetalleAsync(int idPrestamo, int? idPersona, DateTime ahora, CancellationToken ct) =>
        conexion.ConsultarAsync<DetalleHistorial?>(async () =>
        {
            var consulta = Cabeceras(idPersona, ahora).Where(p => p.IdPrestamo == idPrestamo);
            var prestamo = await consulta.SingleOrDefaultAsync(ct);
            if (prestamo is null)
                return null;

            var recursos = await Filas(consulta).Where(f => f.IdRecurso != null).OrderBy(f => f.IdRecurso).ToListAsync(ct);
            var ejemplares = await (
                from detalle in db.DetallePrestamo.AsNoTracking()
                join cabecera in db.PrestamosDelPrestatario(idPersona) on detalle.IdPrestamo equals cabecera.IdPrestamo
                where cabecera.IdPrestamo == idPrestamo
                let ejemplar = detalle.IdEjemplarNavigation
                let devolucion = detalle.DetalleDevolucion
                let procesado = devolucion != null && devolucion.IdDevolucionNavigation.IdPrestamo == idPrestamo
                orderby ejemplar.IdRecurso, ejemplar.CodigoInventario, ejemplar.IdEjemplar
                select new EjemplarHistorial(detalle.IdDetallePrestamo, ejemplar.IdEjemplar, ejemplar.IdRecurso,
                    ejemplar.CodigoInventario, ejemplar.IdRecursoNavigation.Nombre,
                    procesado ? devolucion!.IdDevolucion : null,
                    procesado ? devolucion!.IdDevolucionNavigation.FechaDevolucion : null,
                    procesado ? devolucion!.Resultado : null,
                    procesado ? devolucion!.Observaciones : null)).ToListAsync(ct);

            var devoluciones = await (
                from devolucion in db.Devolucion.AsNoTracking()
                join cabecera in db.PrestamosDelPrestatario(idPersona) on devolucion.IdPrestamo equals cabecera.IdPrestamo
                where cabecera.IdPrestamo == idPrestamo
                orderby devolucion.FechaDevolucion, devolucion.IdDevolucion
                select new DevolucionHistorial(devolucion.IdDevolucion, devolucion.FechaDevolucion, devolucion.Observaciones,
                    devolucion.DetalleDevolucion.Count(d => d.IdDetallePrestamoNavigation.IdPrestamo == idPrestamo),
                    devolucion.DetalleDevolucion.Count(d => d.IdDetallePrestamoNavigation.IdPrestamo == idPrestamo
                        && d.Resultado != "Perdido"))).ToListAsync(ct);

            var restricciones = await (
                from restriccion in db.Restriccion.AsNoTracking()
                let detalle = restriccion.IdDetalleDevolucionNavigation
                where detalle != null && detalle.IdDevolucionNavigation.IdPrestamo == idPrestamo
                join cabecera in db.PrestamosDelPrestatario(idPersona) on detalle!.IdDetallePrestamoNavigation.IdPrestamo equals cabecera.IdPrestamo
                where cabecera.IdPrestamo == idPrestamo && restriccion.IdPersona == cabecera.IdPersonaPrestatario
                orderby restriccion.FechaInicio, restriccion.IdRestriccion
                select new RestriccionHistorial(restriccion.IdRestriccion, detalle!.IdDetallePrestamo,
                    restriccion.IdMultaNavigation.Nombre, restriccion.MotivoAplicado, restriccion.TipoRestriccion,
                    restriccion.Estado, restriccion.FechaInicio, restriccion.FechaFin)).ToListAsync(ct);
            return new DetalleHistorial(prestamo, recursos, ejemplares, devoluciones, restricciones);
        });

    private IQueryable<CabeceraPrestamo> Cabeceras(int? idPersona, DateTime ahora) =>
        from prestamo in db.PrestamosDelPrestatario(idPersona)
        let pendientes = db.Pendientes().Count(d => d.IdPrestamo == prestamo.IdPrestamo)
        let vencido = prestamo.FechaDevolucionPrevista < ahora && pendientes > 0
        let persona = prestamo.IdPersonaPrestatarioNavigation
        select new CabeceraPrestamo
        {
            IdPrestamo = prestamo.IdPrestamo,
            Prestatario = persona.Nombres + " " + persona.Apellidos,
            Rol = db.Usuario.Where(u => u.IdPersona == prestamo.IdPersonaPrestatario)
                .Select(u => u.IdRolNavigation.Nombre).FirstOrDefault(),
            FechaPrestamo = prestamo.FechaPrestamo,
            FechaDevolucionPrevista = prestamo.FechaDevolucionPrevista,
            FechaCierre = prestamo.FechaCierre,
            Observaciones = prestamo.Observaciones,
            EstadoRegistrado = prestamo.Estado,
            UnidadesPrestadas = prestamo.DetallePrestamo.Count,
            UnidadesPendientes = pendientes,
            EstaVencido = vencido,
            TieneIncidencia = vencido || prestamo.Devolucion.Any(d => d.DetalleDevolucion.Any(r =>
                r.IdDetallePrestamoNavigation.IdPrestamo == prestamo.IdPrestamo &&
                (r.Resultado == "Danado" || r.Resultado == "Perdido" || d.FechaDevolucion > prestamo.FechaDevolucionPrevista)))
        };

    private IQueryable<FilaHistorial> Filas(IQueryable<CabeceraPrestamo> cabeceras) =>
        from cabecera in cabeceras
        join fila in db.PorRecurso() on cabecera.IdPrestamo equals fila.IdPrestamo into pares
        from fila in pares.DefaultIfEmpty()
        join recurso in db.Recurso on (int?)fila.IdRecurso equals (int?)recurso.IdRecurso into codigos
        from recurso in codigos.DefaultIfEmpty()
        select new FilaHistorial
        {
            Prestamo = cabecera,
            IdRecurso = (int?)fila.IdRecurso,
            Recurso = fila.Recurso,
            CodigoRecurso = recurso!.Codigo,
            Cantidad = (int?)fila.Cantidad ?? 0,
            CantidadProcesada = (int?)fila.CantidadProcesada ?? 0,
            CantidadRecibida = (int?)fila.CantidadRecibida ?? 0
        };
}
