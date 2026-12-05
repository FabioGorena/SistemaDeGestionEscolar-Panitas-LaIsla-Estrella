using Estrella.Application.Recursos;
using Estrella.Infrastructure.Datos.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

internal sealed class LecturaRecursosSql(GestionEscolarContext db, ConexionEscolar conexion) : ILecturaRecursos
{
    public Task<Pagina<RecursoListado>> ListarAsync(FiltroRecursos filtro, bool catalogo, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var consulta = Filas(catalogo);
            if (filtro.Q is { Length: > 0 } texto)
            {
                consulta = consulta.Where(f => f.Recurso.Codigo.Contains(texto) || f.Recurso.Nombre.Contains(texto)
                    || (f.Recurso.Ubicacion != null && f.Recurso.Ubicacion.Contains(texto))
                    || (f.Recurso.Tipo == "Libro" && f.Libro != null && f.Libro.Autor.Contains(texto)));
            }

            if (filtro.Tipo is { Length: > 0 } tipo)
                consulta = consulta.Where(f => f.Recurso.Tipo == tipo);
            if (filtro.Estado is { Length: > 0 } estado)
                consulta = consulta.Where(f => f.Recurso.Estado == estado);
            if (filtro.Disponibilidad == ValoresRecurso.ConStock)
                consulta = consulta.Where(f => f.Stock.CantidadDisponible > 0);
            if (filtro.Disponibilidad == ValoresRecurso.SinStock)
                consulta = consulta.Where(f => (f.Stock.CantidadDisponible ?? 0) == 0);

            var total = await consulta.CountAsync(ct);
            var salto = checked((filtro.Pagina - 1) * filtro.TamanoPagina);
            List<RecursoListado> items = salto >= total ? [] : await consulta
                .OrderBy(f => f.Recurso.Nombre).ThenBy(f => f.Recurso.IdRecurso)
                .Skip(salto).Take(filtro.TamanoPagina)
                .Select(f => new RecursoListado(f.Recurso.IdRecurso, f.Recurso.Codigo, f.Recurso.Nombre,
                    f.Recurso.Tipo, f.Recurso.Estado, f.Recurso.Ubicacion,
                    f.Recurso.Tipo == "Libro" && f.Libro != null ? f.Libro.Autor : null,
                    f.Recurso.Tipo == "MaterialDidactico" && f.Materia != null ? f.Materia.Nombre : null,
                    f.Recurso.Descripcion, f.Stock.CantidadTotal ?? 0, f.Stock.CantidadDisponible ?? 0))
                .ToListAsync(ct);

            return new Pagina<RecursoListado>(items, filtro.Pagina, filtro.TamanoPagina, total);
        });

    public Task<RecursoDetalle?> ObtenerAsync(int idRecurso, bool catalogo, CancellationToken ct) =>
        conexion.ConsultarAsync(() =>
            Filas(catalogo).Where(f => f.Recurso.IdRecurso == idRecurso)
                .Select(f => new RecursoDetalle(
                    new RecursoListado(f.Recurso.IdRecurso, f.Recurso.Codigo, f.Recurso.Nombre, f.Recurso.Tipo,
                        f.Recurso.Estado, f.Recurso.Ubicacion, f.Recurso.Tipo == "Libro" ? f.Libro!.Autor : null,
                        f.Recurso.Tipo == "MaterialDidactico" ? f.Materia!.Nombre : null, f.Recurso.Descripcion,
                        f.Stock.CantidadTotal ?? 0, f.Stock.CantidadDisponible ?? 0),
                    f.Recurso.FechaRegistro,
                    f.Recurso.Tipo == "Libro" ? f.Libro!.Isbn : null,
                    f.Recurso.Tipo == "Libro" ? f.Libro!.Editorial : null,
                    f.Recurso.Tipo == "Libro" ? f.Libro!.AnioPublicacion : null,
                    f.Recurso.Tipo == "MaterialDidactico" ? f.Material!.IdMateria : null,
                    f.Recurso.Tipo == "MaterialDidactico" ? f.Material!.Formato : null,
                    f.Recurso.Tipo == "MaterialDidactico" ? f.Material!.Nivel : null,
                    f.Libro != null, f.Material != null))
                .SingleOrDefaultAsync(ct));

    public Task<RecursoDisponibilidad?> DisponibilidadAsync(int idRecurso, CancellationToken ct) =>
        conexion.ConsultarAsync(() =>
            db.VwRecursoDisponibilidad.AsNoTracking().Where(v => v.IdRecurso == idRecurso)
                .Select(v => new RecursoDisponibilidad(v.IdRecurso, v.Estado,
                    v.CantidadTotal ?? 0, v.CantidadDisponible ?? 0))
                .SingleOrDefaultAsync(ct));

    private IQueryable<FilaRecurso> Filas(bool catalogo) =>
        from recurso in db.Recurso.AsNoTracking()
        join stock in db.VwRecursoDisponibilidad on recurso.IdRecurso equals stock.IdRecurso
        join libro in db.Libro on recurso.IdRecurso equals libro.IdRecurso into libros
        from libro in libros.DefaultIfEmpty()
        join material in db.MaterialDidactico on recurso.IdRecurso equals material.IdRecurso into materiales
        from material in materiales.DefaultIfEmpty()
        join materia in db.Materia on material!.IdMateria equals (int?)materia.IdMateria into materias
        from materia in materias.DefaultIfEmpty()
        where !catalogo || recurso.Estado != "Baja"
        select new FilaRecurso { Recurso = recurso, Stock = stock, Libro = libro, Material = material, Materia = materia };

    private sealed class FilaRecurso
    {
        public required Recurso Recurso { get; init; }
        public required VwRecursoDisponibilidad Stock { get; init; }
        public Libro? Libro { get; init; }
        public MaterialDidactico? Material { get; init; }
        public Materia? Materia { get; init; }
    }
}
