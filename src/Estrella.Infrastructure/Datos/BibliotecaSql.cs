using System.Data;
using Estrella.Application.Biblioteca;
using Estrella.Application.Recursos;
using Estrella.Infrastructure.Datos.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Estrella.Infrastructure.Datos;

internal sealed class BibliotecaSql(GestionEscolarContext db, ConexionEscolar conexion) : IDatosBiblioteca
{
    private const int TamanoPagina = 12;

    public Task<ResultadoBiblioteca> OperarAsync(Func<Task<ResultadoBiblioteca>> operacion, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await using var comando = db.Database.GetDbConnection().CreateCommand();
            comando.Transaction = transaccion.GetDbTransaction();
            comando.CommandText = """
                DECLARE @resultado int;
                EXEC @resultado = sys.sp_getapplock @Resource = N'Estrella.CU03.CU06',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
                SELECT @resultado;
                """;
            if ((int)(await comando.ExecuteScalarAsync(ct) ?? -999) < 0)
            {
                ct.ThrowIfCancellationRequested();
                return new ResultadoBiblioteca("Biblioteca está procesando otra operación. Actualiza e inténtalo de nuevo.");
            }

            var resultado = await operacion();
            if (resultado.Error is null)
                await transaccion.CommitAsync(ct);
            return resultado;
        });

    public Task<IReadOnlyList<OpcionPrestamo>> PrestamosAsync(bool soloIncidencias, CancellationToken ct) =>
        conexion.ConsultarAsync<IReadOnlyList<OpcionPrestamo>>(async () =>
            await db.Prestamo.AsNoTracking()
                .Where(p => p.DetallePrestamo.Any(d => !soloIncidencias ||
                    (d.DetalleDevolucion != null && (d.DetalleDevolucion.Resultado == "Danado" ||
                        d.DetalleDevolucion.Resultado == "Perdido"))))
                .OrderBy(p => p.Estado == "Devuelto").ThenByDescending(p => p.IdPrestamo)
                .Select(p => new OpcionPrestamo(p.IdPrestamo,
                    p.IdPersonaPrestatarioNavigation.Nombres + " " + p.IdPersonaPrestatarioNavigation.Apellidos,
                    p.Estado, p.DetallePrestamo.Any(d => d.DetalleDevolucion != null &&
                        d.DetalleDevolucion.Resultado == "Perdido"))).ToListAsync(ct));

    public Task<IReadOnlyList<OpcionPersona>> PersonasAsync(CancellationToken ct) =>
        conexion.ConsultarAsync<IReadOnlyList<OpcionPersona>>(async () =>
            await db.Persona.AsNoTracking().OrderBy(p => p.Apellidos).ThenBy(p => p.Nombres).ThenBy(p => p.IdPersona)
                .Select(p => new OpcionPersona(p.IdPersona, p.Nombres + " " + p.Apellidos)).ToListAsync(ct));

    public Task<ReglaMulta?> ReglaAsync(int id, CancellationToken ct) =>
        conexion.ConsultarAsync(() => ProyectarReglas(db.Multa.Where(m => m.IdMulta == id)).SingleOrDefaultAsync(ct));

    public Task<bool> ReglaAplicadaAsync(int id, CancellationToken ct) =>
        db.Restriccion.AnyAsync(r => r.IdMulta == id, ct);

    public async Task ActualizarReglaAsync(ReglaMulta regla, CancellationToken ct)
    {
        var multa = await db.Multa.SingleAsync(m => m.IdMulta == regla.Id, ct);
        multa.Nombre = regla.Nombre;
        multa.Causa = regla.Causa;
        multa.TipoRestriccion = regla.Tipo;
        multa.DuracionDias = regla.Dias;
        multa.VigenteDesde = regla.Desde;
        multa.Activa = regla.Activa;
        await db.SaveChangesAsync(ct);
    }

    public Task<PrestamoBiblioteca?> PrestamoAsync(int id, CancellationToken ct) =>
        conexion.ConsultarAsync(() => db.Prestamo.AsNoTracking().Where(p => p.IdPrestamo == id)
            .Select(p => new PrestamoBiblioteca(p.IdPrestamo, p.IdPersonaPrestatario,
                p.IdPersonaPrestatarioNavigation.Nombres + " " + p.IdPersonaPrestatarioNavigation.Apellidos,
                p.FechaPrestamo, p.FechaDevolucionPrevista, p.Estado,
                p.DetallePrestamo.OrderBy(d => d.IdDetallePrestamo).Select(d => new UnidadPrestada(
                    d.IdDetallePrestamo, d.IdEjemplarNavigation.CodigoInventario,
                    d.IdEjemplarNavigation.IdRecursoNavigation.Nombre,
                    d.DetalleDevolucion == null ? null : d.DetalleDevolucion.IdDetalleDevolucion,
                    d.DetalleDevolucion == null ? null : d.DetalleDevolucion.Resultado,
                    d.DetalleDevolucion == null ? null : d.DetalleDevolucion.Observaciones)).ToList()))
            .SingleOrDefaultAsync(ct));

    public Task<Pagina<ReglaMulta>> ReglasAsync(int pagina, CancellationToken ct) =>
        conexion.ConsultarAsync(() => PaginarAsync(ProyectarReglas(db.Multa.OrderBy(m => m.Nombre)), pagina, ct));

    public Task<IReadOnlyList<ReglaMulta>> ReglasActivasAsync(string causa, CancellationToken ct) =>
        conexion.ConsultarAsync<IReadOnlyList<ReglaMulta>>(async () =>
            await ProyectarReglas(db.Multa.Where(m => m.Causa == causa && m.Activa).OrderBy(m => m.Nombre)).ToListAsync(ct));

    public Task<Pagina<RestriccionBiblioteca>> RestriccionesAsync(int pagina, int? persona, string? estado,
        DateTime ahora, CancellationToken ct) => conexion.ConsultarAsync(() =>
    {
        var consulta = db.Restriccion.AsNoTracking();
        if (persona is int idPersona)
            consulta = consulta.Where(r => r.IdPersona == idPersona);
        consulta = estado switch
        {
            "Activa" => consulta.Where(r => r.Estado == "Vigente" && r.FechaInicio <= ahora &&
                (r.FechaFin == null || r.FechaFin > ahora)),
            "Vencida" => consulta.Where(r => r.Estado == "Vigente" && r.FechaFin <= ahora),
            "Finalizada" or "Anulada" => consulta.Where(r => r.Estado == estado),
            _ => consulta
        };
        return PaginarAsync(consulta.OrderByDescending(r => r.IdRestriccion).Select(r => new RestriccionBiblioteca(
            r.IdRestriccion, r.IdPersonaNavigation.Nombres + " " + r.IdPersonaNavigation.Apellidos,
            r.IdMultaNavigation.Nombre, r.TipoRestriccion, r.MotivoAplicado, r.FechaInicio, r.FechaFin, r.Estado,
            r.IdDetalleDevolucionNavigation == null ? null : r.IdDetalleDevolucionNavigation.IdDetallePrestamoNavigation.IdPrestamo,
            r.IdDetalleDevolucionNavigation == null ? null : r.IdDetalleDevolucionNavigation.IdDetallePrestamoNavigation.IdEjemplarNavigation.CodigoInventario,
            r.IdDetalleDevolucionNavigation == null ? null : r.IdDetalleDevolucionNavigation.Resultado,
            r.IdDetalleDevolucionNavigation == null ? null : r.IdDetalleDevolucionNavigation.Observaciones, r.IdMultaNavigation.Causa)), pagina, ct);
    });

    public Task<bool> PersonalBibliotecaAsync(int id, CancellationToken ct) =>
        db.Personal.AnyAsync(p => p.IdPersona == id && p.Estado == "Activo" &&
            p.TipoPersonal == "Apoyo" && p.IdPersonaNavigation.Activo, ct);

    public Task<bool> NombreRegistradoAsync(string nombre, int excluirId, CancellationToken ct) =>
        db.Multa.AnyAsync(m => m.Nombre == nombre && m.IdMulta != excluirId, ct);

    public Task<RetrasoRegistrado?> BuscarRetrasoAsync(int idPrestamo, int idPersona, CancellationToken ct)
    {
        var motivo = ControlBiblioteca.PrefijoVencimiento + idPrestamo.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ControlBiblioteca.SufijoVencimiento;
        return db.Restriccion.Where(r => r.IdPersona == idPersona && r.IdMultaNavigation.Causa == "Retraso" &&
                ((r.IdDetalleDevolucionNavigation != null &&
                    r.IdDetalleDevolucionNavigation.IdDetallePrestamoNavigation.IdPrestamo == idPrestamo) ||
                 (r.IdDetalleDevolucion == null && EF.Functions.Collate(r.MotivoAplicado, "Latin1_General_100_BIN2") == motivo)))
            .OrderByDescending(r => r.IdDetalleDevolucion != null).ThenBy(r => r.IdRestriccion)
            .Select(r => new RetrasoRegistrado(r.IdRestriccion, r.IdDetalleDevolucion != null)).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<PrestamoVencido>> VencidosSinRestriccionAsync(DateTime ahora, CancellationToken ct) =>
        await db.Prestamo.Where(p => p.FechaDevolucionPrevista < ahora &&
                (p.Estado == "Prestado" || p.Estado == "Vencido" || p.Estado == "DevueltoParcial") &&
                p.DetallePrestamo.Any(d => d.DetalleDevolucion == null) &&
                !db.Restriccion.Any(r => r.IdPersona == p.IdPersonaPrestatario && r.IdMultaNavigation.Causa == "Retraso" &&
                    ((r.IdDetalleDevolucionNavigation != null &&
                        r.IdDetalleDevolucionNavigation.IdDetallePrestamoNavigation.IdPrestamo == p.IdPrestamo) ||
                     (r.IdDetalleDevolucion == null &&
                        EF.Functions.Collate(r.MotivoAplicado, "Latin1_General_100_BIN2") ==
                        ControlBiblioteca.PrefijoVencimiento + p.IdPrestamo.ToString() + ControlBiblioteca.SufijoVencimiento))))
            .OrderBy(p => p.FechaDevolucionPrevista).ThenBy(p => p.IdPrestamo).Take(100)
            .Select(p => new PrestamoVencido(p.IdPrestamo, p.IdPersonaPrestatario)).ToListAsync(ct);

    public async Task<IReadOnlyList<int>> RegistrarRetrasosAsync(IReadOnlyList<NuevaRestriccion> restricciones, CancellationToken ct)
    {
        var nuevas = restricciones.Select(CrearRestriccion).ToArray();
        db.Restriccion.AddRange(nuevas);
        await db.SaveChangesAsync(ct);
        return nuevas.Select(r => r.IdRestriccion).ToArray();
    }

    public Task<IReadOnlyList<int>> ReglasAplicadasAsync(int idIncidencia, CancellationToken ct) =>
        conexion.ConsultarAsync<IReadOnlyList<int>>(async () =>
            await db.Restriccion.Where(r => r.IdDetalleDevolucion == idIncidencia)
                .Select(r => r.IdMulta).ToListAsync(ct));

    public async Task RegistrarReglaAsync(ReglaMulta regla, CancellationToken ct)
    {
        db.Multa.Add(new Multa
        {
            Nombre = regla.Nombre, Causa = regla.Causa, TipoRestriccion = regla.Tipo, DuracionDias = regla.Dias,
            VigenteDesde = regla.Desde, Activa = regla.Activa
        });
        await db.SaveChangesAsync(ct);
    }

    public Task<IReadOnlyList<ImpedimentoPrestamo>> ImpedimentosPrestamoAsync(int idPersona, DateTime ahora, CancellationToken ct) =>
        conexion.ConsultarAsync<IReadOnlyList<ImpedimentoPrestamo>>(async () =>
            await db.Restriccion.AsNoTracking()
                .Where(r => r.IdPersona == idPersona && r.Estado == "Vigente" &&
                    r.TipoRestriccion == "SuspensionPrestamo" && r.FechaInicio <= ahora &&
                    (r.FechaFin == null || r.FechaFin > ahora))
                .OrderByDescending(r => r.IdRestriccion)
                .Select(r => new ImpedimentoPrestamo(r.IdRestriccion, r.IdMultaNavigation.Nombre, r.MotivoAplicado, r.FechaFin))
                .ToListAsync(ct));

    public async Task<IReadOnlyList<int>> RegistrarResultadosAsync(int idPrestamo, int idPersonal, DateTime ahora,
        IReadOnlyList<Recepcion> unidades, bool cerrar, bool soloPerdidas,
        IReadOnlyList<RestriccionPorUnidad> restricciones, int? vincularRetraso, CancellationToken ct)
    {
        var prestamo = await db.Prestamo.SingleAsync(p => p.IdPrestamo == idPrestamo, ct);
        var ids = unidades.Select(u => u.Id).ToArray();
        var detalles = await db.DetallePrestamo.Where(d => d.IdPrestamo == idPrestamo && ids.Contains(d.IdDetallePrestamo))
            .Include(d => d.IdEjemplarNavigation).ToDictionaryAsync(d => d.IdDetallePrestamo, ct);

        // El esquema utiliza esta cabecera también para persistir incidencias de unidades no recibidas.
        var devolucion = new Devolucion
        {
            IdPrestamo = idPrestamo, IdPersonalRecibe = idPersonal, FechaDevolucion = ahora,
            Observaciones = soloPerdidas ? "Reporte de ejemplares no entregados. Sin recepción física." : null
        };
        foreach (var unidad in unidades.OrderBy(u => u.Id))
        {
            detalles[unidad.Id].IdEjemplarNavigation.Estado = unidad.Resultado == "Bueno" ? "Disponible" : unidad.Resultado!;
            devolucion.DetalleDevolucion.Add(new DetalleDevolucion
            {
                IdDetallePrestamo = unidad.Id, Resultado = unidad.Resultado!, Observaciones = unidad.Observaciones
            });
        }

        prestamo.Estado = cerrar ? "Devuelto" : "DevueltoParcial";
        prestamo.FechaCierre = cerrar ? ahora : null;
        db.Devolucion.Add(devolucion);
        var detallesPorUnidad = devolucion.DetalleDevolucion.ToDictionary(d => d.IdDetallePrestamo);
        var aplicadas = new List<Restriccion>();
        foreach (var solicitud in restricciones)
        {
            var restriccion = CrearRestriccion(solicitud.Restriccion);
            restriccion.IdDetalleDevolucionNavigation = detallesPorUnidad[solicitud.IdDetallePrestamo];
            aplicadas.Add(restriccion);
        }

        if (vincularRetraso is int id)
        {
            var previa = await db.Restriccion.SingleAsync(r => r.IdRestriccion == id && r.IdDetalleDevolucion == null, ct);
            previa.IdDetalleDevolucionNavigation = detallesPorUnidad[unidades.Min(u => u.Id)];
        }

        db.Restriccion.AddRange(aplicadas);
        await db.SaveChangesAsync(ct);
        return aplicadas.Select(r => r.IdRestriccion).ToArray();
    }

    public async Task<int> RegistrarRestriccionAsync(int idIncidencia, NuevaRestriccion datos, CancellationToken ct)
    {
        var restriccion = CrearRestriccion(datos);
        restriccion.IdDetalleDevolucion = idIncidencia;
        db.Restriccion.Add(restriccion);
        await db.SaveChangesAsync(ct);
        return restriccion.IdRestriccion;
    }

    public async Task<bool> FinalizarAsync(int id, DateTime ahora, CancellationToken ct)
    {
        var restriccion = await db.Restriccion.SingleOrDefaultAsync(r => r.IdRestriccion == id && r.Estado == "Vigente", ct);
        if (restriccion is null)
            return false;

        restriccion.Estado = "Finalizada";
        if (ahora > restriccion.FechaInicio && (restriccion.FechaFin is null || ahora < restriccion.FechaFin))
            restriccion.FechaFin = ahora;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static Restriccion CrearRestriccion(NuevaRestriccion datos) => new()
    {
        IdPersona = datos.IdPersona, IdMulta = datos.Regla.Id, MotivoAplicado = datos.Motivo,
        TipoRestriccion = datos.Regla.Tipo, FechaInicio = datos.Inicio, FechaFin = datos.Fin, Estado = "Vigente"
    };

    private static IQueryable<ReglaMulta> ProyectarReglas(IQueryable<Multa> consulta) =>
        consulta.Select(m => new ReglaMulta(m.IdMulta, m.Nombre, m.Causa, m.TipoRestriccion,
            m.DuracionDias, m.VigenteDesde, m.Activa));

    private static async Task<Pagina<T>> PaginarAsync<T>(IQueryable<T> consulta, int pagina, CancellationToken ct)
    {
        var total = await consulta.CountAsync(ct);
        var actual = Math.Clamp(pagina, 1, Math.Max(1, (int)Math.Ceiling(total / (double)TamanoPagina)));
        var filas = await consulta.Skip((actual - 1) * TamanoPagina).Take(TamanoPagina).ToListAsync(ct);
        return new(filas, actual, TamanoPagina, total);
    }
}
