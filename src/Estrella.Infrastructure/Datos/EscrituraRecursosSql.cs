using System.Data;
using Estrella.Application.Recursos;
using Estrella.Infrastructure.Datos.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Estrella.Infrastructure.Datos;

/// <summary>Escrituras del CU01 sobre Recurso, Libro, MaterialDidactico y Ejemplar, con registro en Auditoria.</summary>
internal sealed class EscrituraRecursosSql(GestionEscolarContext db, ConexionEscolar conexion) : IEscrituraRecursos
{
    private const int LargoValorAuditoria = 400;

    public Task<ResultadoRecurso> OperarAsync(Func<Task<ResultadoRecurso>> operacion, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await using var comando = db.Database.GetDbConnection().CreateCommand();
            comando.Transaction = transaccion.GetDbTransaction();
            comando.CommandText = """
                DECLARE @resultado int;
                EXEC @resultado = sys.sp_getapplock @Resource = N'Estrella.CU01',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
                SELECT @resultado;
                """;
            if ((int)(await comando.ExecuteScalarAsync(ct) ?? -999) < 0)
            {
                ct.ThrowIfCancellationRequested();
                return ResultadoRecurso.Conflicto("El inventario está procesando otra operación. Actualiza e inténtalo de nuevo.");
            }

            var resultado = await operacion();
            if (resultado.Correcto)
                await transaccion.CommitAsync(ct);
            db.ChangeTracker.Clear();
            return resultado;
        });

    public Task<IReadOnlyList<OpcionMateria>> MateriasAsync(CancellationToken ct) =>
        conexion.ConsultarAsync<IReadOnlyList<OpcionMateria>>(async () =>
            await db.Materia.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ThenBy(m => m.IdMateria)
                .Select(m => new OpcionMateria(m.IdMateria, m.Nombre)).ToListAsync(ct));

    public Task<bool> MateriaActivaAsync(int idMateria, CancellationToken ct) =>
        db.Materia.AnyAsync(m => m.IdMateria == idMateria && m.Activo, ct);

    public Task<bool> CodigoRegistradoAsync(string codigo, int excluirId, CancellationToken ct) =>
        db.Recurso.AnyAsync(r => r.Codigo == codigo && r.IdRecurso != excluirId, ct);

    public Task<RecursoActual?> ActualAsync(int idRecurso, CancellationToken ct) =>
        db.Recurso.AsNoTracking().Where(r => r.IdRecurso == idRecurso)
            .Select(r => new RecursoActual(r.IdRecurso, r.Estado, new RecursoValidado(
                r.Codigo, r.Nombre, r.Tipo, r.Descripcion, r.Ubicacion,
                r.Libro == null ? null : new DatosLibro(r.Libro.Autor, r.Libro.Isbn, r.Libro.Editorial, r.Libro.AnioPublicacion),
                r.MaterialDidactico == null ? null
                    : new DatosMaterial(r.MaterialDidactico.IdMateria, r.MaterialDidactico.Formato, r.MaterialDidactico.Nivel))))
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<string>> CodigosInventarioAsync(string prefijo, CancellationToken ct) =>
        await db.Ejemplar.Where(e => e.CodigoInventario.StartsWith(prefijo)).Select(e => e.CodigoInventario).ToListAsync(ct);

    public async Task<int> CrearAsync(RecursoValidado datos, IReadOnlyList<string> codigosEjemplar, int idUsuario,
        DateTime ahora, CancellationToken ct)
    {
        var recurso = new Recurso
        {
            Codigo = datos.Codigo, Nombre = datos.Nombre, Tipo = datos.Tipo, Descripcion = datos.Descripcion,
            Ubicacion = datos.Ubicacion, Estado = "Disponible", FechaRegistro = DateOnly.FromDateTime(ahora)
        };
        if (datos.Libro is { } libro)
        {
            recurso.Libro = new Libro
            {
                Autor = libro.Autor!, Isbn = libro.Isbn, Editorial = libro.Editorial, AnioPublicacion = libro.AnioPublicacion
            };
        }
        if (datos.Material is { } material)
            recurso.MaterialDidactico = new MaterialDidactico { IdMateria = material.IdMateria, Formato = material.Formato, Nivel = material.Nivel };
        foreach (var codigo in codigosEjemplar)
            recurso.Ejemplar.Add(new Ejemplar { CodigoInventario = codigo, Estado = "Disponible" });

        db.Recurso.Add(recurso);
        await db.SaveChangesAsync(ct);

        Auditar(idUsuario, ahora, "Crear", "Recurso", recurso.IdRecurso, null, null, $"{recurso.Codigo} · {recurso.Nombre}",
            codigosEjemplar.Count == 0 ? "Alta sin ejemplares" : $"Alta con {codigosEjemplar.Count} ejemplares");
        foreach (var ejemplar in recurso.Ejemplar)
            Auditar(idUsuario, ahora, "Crear", "Ejemplar", ejemplar.IdEjemplar, null, null, ejemplar.CodigoInventario, "Alta del recurso");
        await db.SaveChangesAsync(ct);
        return recurso.IdRecurso;
    }

    public async Task ActualizarAsync(int idRecurso, RecursoValidado datos, IReadOnlyList<CampoModificado> cambios,
        int idUsuario, DateTime ahora, CancellationToken ct)
    {
        var recurso = await db.Recurso.Include(r => r.Libro).Include(r => r.MaterialDidactico)
            .SingleAsync(r => r.IdRecurso == idRecurso, ct);
        recurso.Codigo = datos.Codigo;
        recurso.Nombre = datos.Nombre;
        recurso.Descripcion = datos.Descripcion;
        recurso.Ubicacion = datos.Ubicacion;

        if (datos.Libro is { } libro)
        {
            recurso.Libro ??= new Libro { IdRecurso = idRecurso };
            recurso.Libro.Autor = libro.Autor!;
            recurso.Libro.Isbn = libro.Isbn;
            recurso.Libro.Editorial = libro.Editorial;
            recurso.Libro.AnioPublicacion = libro.AnioPublicacion;
        }
        if (datos.Material is { } material)
        {
            recurso.MaterialDidactico ??= new MaterialDidactico { IdRecurso = idRecurso };
            recurso.MaterialDidactico.IdMateria = material.IdMateria;
            recurso.MaterialDidactico.Formato = material.Formato;
            recurso.MaterialDidactico.Nivel = material.Nivel;
        }

        foreach (var cambio in cambios)
            Auditar(idUsuario, ahora, "Modificar", "Recurso", idRecurso, cambio.Campo, cambio.Anterior, cambio.Nuevo, null);
        await db.SaveChangesAsync(ct);
    }

    public Task<int> EjemplaresEnPrestamoAsync(int idRecurso, CancellationToken ct) =>
        EnPrestamo(db.Ejemplar.Where(e => e.IdRecurso == idRecurso)).CountAsync(ct);

    public Task<int> SolicitudesAbiertasAsync(int idRecurso, CancellationToken ct) =>
        db.Solicitud.CountAsync(s => s.IdRecurso == idRecurso &&
            (s.Estado == "Pendiente" || (s.Estado == "Aprobada" && s.Prestamo == null)), ct);

    public async Task CambiarEstadoAsync(int idRecurso, string anterior, string nuevo, string? motivo,
        int idUsuario, DateTime ahora, CancellationToken ct)
    {
        var recurso = await db.Recurso.SingleAsync(r => r.IdRecurso == idRecurso, ct);
        recurso.Estado = nuevo;
        Auditar(idUsuario, ahora, "CambiarEstado", "Recurso", idRecurso, "estado", anterior, nuevo, motivo);
        await db.SaveChangesAsync(ct);
    }

    public Task<Pagina<EjemplarRecurso>> EjemplaresAsync(int idRecurso, FiltroEjemplares filtro, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var consulta = db.Ejemplar.AsNoTracking().Where(e => e.IdRecurso == idRecurso);
            if (filtro.Estado is { Length: > 0 } estado)
                consulta = consulta.Where(e => e.Estado == estado);

            var total = await consulta.CountAsync(ct);
            var salto = checked((filtro.Pagina - 1) * filtro.TamanoPagina);
            List<EjemplarRecurso> items = salto >= total ? [] : await Proyectar(consulta
                    .OrderBy(e => e.CodigoInventario).ThenBy(e => e.IdEjemplar)
                    .Skip(salto).Take(filtro.TamanoPagina))
                .ToListAsync(ct);
            return new Pagina<EjemplarRecurso>(items, filtro.Pagina, filtro.TamanoPagina, total);
        });

    public Task<EjemplarRecurso?> EjemplarAsync(int idRecurso, int idEjemplar, CancellationToken ct) =>
        Proyectar(db.Ejemplar.AsNoTracking().Where(e => e.IdEjemplar == idEjemplar && e.IdRecurso == idRecurso))
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<int>> AgregarEjemplaresAsync(int idRecurso, IReadOnlyList<string> codigos,
        int idUsuario, DateTime ahora, CancellationToken ct)
    {
        var nuevos = codigos.Select(c => new Ejemplar { IdRecurso = idRecurso, CodigoInventario = c, Estado = "Disponible" }).ToArray();
        db.Ejemplar.AddRange(nuevos);
        await db.SaveChangesAsync(ct);

        foreach (var ejemplar in nuevos)
            Auditar(idUsuario, ahora, "Crear", "Ejemplar", ejemplar.IdEjemplar, null, null, ejemplar.CodigoInventario,
                $"Ingreso al inventario del recurso #{idRecurso}");
        await db.SaveChangesAsync(ct);
        return nuevos.Select(e => e.IdEjemplar).ToArray();
    }

    public async Task CambiarEstadoEjemplarAsync(int idEjemplar, string anterior, string nuevo, string? motivo,
        int idUsuario, DateTime ahora, CancellationToken ct)
    {
        var ejemplar = await db.Ejemplar.SingleAsync(e => e.IdEjemplar == idEjemplar, ct);
        ejemplar.Estado = nuevo;
        Auditar(idUsuario, ahora, "CambiarEstado", "Ejemplar", idEjemplar, "estado", anterior, nuevo, motivo);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Un ejemplar está en préstamo si figura en un detalle sin devolución de un préstamo abierto.</summary>
    private static IQueryable<Ejemplar> EnPrestamo(IQueryable<Ejemplar> ejemplares) =>
        ejemplares.Where(e => e.DetallePrestamo.Any(d => d.DetalleDevolucion == null && d.IdPrestamoNavigation.Estado != "Devuelto"));

    private static IQueryable<EjemplarRecurso> Proyectar(IQueryable<Ejemplar> ejemplares) =>
        ejemplares.Select(e => new EjemplarRecurso(e.IdEjemplar, e.CodigoInventario, e.Estado,
            e.DetallePrestamo.Any(d => d.DetalleDevolucion == null && d.IdPrestamoNavigation.Estado != "Devuelto")));

    private void Auditar(int idUsuario, DateTime ahora, string accion, string entidad, int idRegistro,
        string? campo, string? anterior, string? nuevo, string? motivo) =>
        db.Auditoria.Add(new Auditoria
        {
            IdUsuario = idUsuario, FechaHora = ahora, Accion = accion, Entidad = entidad, IdRegistro = idRegistro,
            Campo = campo, ValorAnterior = Recortar(anterior), ValorNuevo = Recortar(nuevo), Motivo = Recortar(motivo)
        });

    private static string? Recortar(string? valor) =>
        valor is { Length: > LargoValorAuditoria } ? valor[..LargoValorAuditoria] : valor;
}
