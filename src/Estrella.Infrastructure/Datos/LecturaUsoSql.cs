using Estrella.Application.Consultas;
using Estrella.Application.Recursos;
using Estrella.Application.Uso;
using Estrella.Infrastructure.Datos.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

internal sealed class LecturaUsoSql(GestionEscolarContext db, ConexionEscolar conexion) : ILecturaUso
{
    private const int LimiteRanking = 8;

    public Task<ResumenUso> ResumenAsync(RangoCalendario periodo, int umbral, int pagina, int tamano, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var historial = Historial(periodo);
            var indicadores = await IndicadoresAsync(historial, ct);
            var porTipo = await (
                from prestamo in historial
                join recurso in db.Recurso on prestamo.IdRecurso equals recurso.IdRecurso
                group prestamo by recurso.Tipo into grupo
                orderby grupo.Key
                select new DistribucionUso(grupo.Key, grupo.Count(), grupo.Sum(h => (long)(h.Cantidad ?? 0))))
                .ToListAsync(ct);
            var porRol = await (
                from prestamo in historial
                join usuario in db.Usuario on (int?)prestamo.IdPersona equals usuario.IdPersona into cuentas
                from usuario in cuentas.DefaultIfEmpty()
                join rol in db.Rol on (int?)usuario!.IdRol equals (int?)rol.IdRol into roles
                from rol in roles.DefaultIfEmpty()
                group prestamo by rol!.Nombre into grupo
                orderby grupo.Key
                select new DistribucionUso(grupo.Key ?? ReglasConsulta.SinDato, grupo.Count(), grupo.Sum(h => (long)(h.Cantidad ?? 0))))
                .ToListAsync(ct);

            var uso = historial.GroupBy(h => h.IdRecurso).Select(g => new
            {
                Id = g.Key, Prestamos = (int?)g.Count(), Unidades = (long?)g.Sum(h => (long)(h.Cantidad ?? 0))
            });
            var inventario = db.VwRecursoDisponibilidad.AsNoTracking().Where(recurso => recurso.Estado != "Baja");
            var ranking = from recurso in inventario
                          join agregado in uso on recurso.IdRecurso equals agregado.Id into usosRecurso
                          from agregado in usosRecurso.DefaultIfEmpty()
                          select new
                          {
                              recurso.IdRecurso, recurso.Codigo, recurso.Nombre, recurso.Tipo,
                              Prestamos = agregado.Prestamos ?? 0, Unidades = agregado.Unidades ?? 0
                          };

            var mayor = await ranking.Where(r => r.Prestamos > 0).OrderByDescending(r => r.Prestamos)
                .ThenBy(r => r.Nombre).ThenBy(r => r.IdRecurso).Take(LimiteRanking)
                .Select(r => new RecursoUso(r.IdRecurso, r.Codigo, r.Nombre, r.Tipo, r.Prestamos, r.Unidades)).ToListAsync(ct);
            var menor = await ranking.OrderBy(r => r.Prestamos).ThenBy(r => r.Nombre)
                .ThenBy(r => r.IdRecurso).Take(LimiteRanking)
                .Select(r => new RecursoUso(r.IdRecurso, r.Codigo, r.Nombre, r.Tipo, r.Prestamos, r.Unidades)).ToListAsync(ct);

            var stockBajo = inventario.Where(recurso => (recurso.CantidadDisponible ?? 0) <= umbral);
            var total = await stockBajo.CountAsync(ct);
            var stock = await stockBajo.OrderBy(r => r.CantidadDisponible ?? 0).ThenBy(r => r.Nombre).ThenBy(r => r.IdRecurso)
                .Skip((pagina - 1) * tamano).Take(tamano)
                .Select(r => new StockReducido(r.IdRecurso, r.Codigo, r.Nombre, r.CantidadDisponible ?? 0, r.CantidadTotal ?? 0))
                .ToListAsync(ct);

            return new ResumenUso(periodo, umbral, indicadores, mayor, menor, porTipo, porRol,
                new Pagina<StockReducido>(stock, pagina, tamano, total));
        });

    public Task<ActividadRecurso> ActividadAsync(int idRecurso, RangoCalendario periodo, int pagina, int tamano, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var historial = Historial(periodo).Where(p => p.IdRecurso == idRecurso);
            var indicadores = await IndicadoresAsync(historial, ct);
            var meses = await historial.GroupBy(p => new { p.FechaPrestamo.Year, p.FechaPrestamo.Month })
                .Select(g => new UsoMensual(g.Key.Year, g.Key.Month, g.Count(), g.Sum(p => (long)(p.Cantidad ?? 0))))
                .ToListAsync(ct);

            var recientes = await historial.OrderByDescending(p => p.FechaPrestamo).ThenByDescending(p => p.IdPrestamo)
                .Skip((pagina - 1) * tamano).Take(tamano)
                .Select(p => new UsoReciente(p.IdPrestamo, p.Prestatario,
                    db.Usuario.Where(u => u.IdPersona == p.IdPersona).Select(u => u.IdRolNavigation.Nombre).FirstOrDefault(),
                    null, p.FechaPrestamo, p.Cantidad ?? 0)).ToListAsync(ct);
            if (recientes.Count > 0)
            {
                var ids = recientes.Select(p => p.IdPrestamo).ToArray();
                var cursos = await (
                    from prestamo in db.Prestamo.AsNoTracking()
                    join inscripcion in db.Inscripcion on prestamo.IdPersonaPrestatario equals inscripcion.IdEstudiante
                    where ids.Contains(prestamo.IdPrestamo) && inscripcion.Estado == "Activa"
                        && inscripcion.FechaInscripcion <= prestamo.FechaPrestamo
                        && inscripcion.IdGestionNavigation.FechaInicio <= DateOnly.FromDateTime(prestamo.FechaPrestamo)
                        && inscripcion.IdGestionNavigation.FechaFin >= DateOnly.FromDateTime(prestamo.FechaPrestamo)
                    group (inscripcion.IdParaleloNavigation.IdCursoNavigation.Nombre + " " + inscripcion.IdParaleloNavigation.Letra)
                        by prestamo.IdPrestamo into coincidencias
                    where coincidencias.Count() == 1
                    select new { Id = coincidencias.Key, Curso = coincidencias.Max() })
                    .ToDictionaryAsync(c => c.Id, c => c.Curso, ct);
                recientes = recientes.Select(p => p with { Curso = cursos.GetValueOrDefault(p.IdPrestamo) }).ToList();
            }

            return new ActividadRecurso(indicadores, meses,
                new Pagina<UsoReciente>(recientes, pagina, tamano, indicadores.PrestamosPorRecurso));
        });

    private IQueryable<VwHistorialPrestamos> Historial(RangoCalendario periodo)
    {
        var historial = db.VwHistorialPrestamos.AsNoTracking();
        if (periodo.Inicio is { } inicio)
            historial = historial.Where(h => h.FechaPrestamo >= inicio);
        if (periodo.FinExclusivo is { } fin)
            historial = historial.Where(h => h.FechaPrestamo < fin);
        return historial;
    }

    private static async Task<IndicadoresUso> IndicadoresAsync(IQueryable<VwHistorialPrestamos> historial, CancellationToken ct)
    {
        var resumen = await historial.GroupBy(_ => 1).Select(g => new IndicadoresUso(
            g.Select(h => h.IdPrestamo).Distinct().Count(), g.Count(), g.Sum(h => (long)(h.Cantidad ?? 0))))
            .FirstOrDefaultAsync(ct);
        return resumen ?? new IndicadoresUso(0, 0, 0);
    }
}
