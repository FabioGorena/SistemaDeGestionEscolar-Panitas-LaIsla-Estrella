using System.Data;
using Estrella.Application;
using Estrella.Application.Alertas;
using Estrella.Application.Consultas;
using Estrella.Infrastructure.Datos.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Estrella.Infrastructure.Datos;

internal sealed class AlertasSql(GestionEscolarContext db, ConexionEscolar conexion) : IAlertasEstrella
{
    public Task<AvisosPersonales> PersonalesAsync(int idPersona, FiltroAvisos filtro, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var visibles = Visibles(idPersona);
            var noLeidas = await visibles.CountAsync(n => n.Estado == EntregaAlerta.Enviada, ct);
            var consulta = filtro.NoLeidas ? visibles.Where(n => n.Estado == EntregaAlerta.Enviada) : visibles;
            var total = filtro.NoLeidas ? noLeidas : await consulta.CountAsync(ct);
            var avisos = await consulta.OrderByDescending(n => n.FechaEnvio ?? n.FechaCreacion)
                .ThenByDescending(n => n.IdNotificacion).Skip((filtro.Pagina - 1) * filtro.TamanoPagina).Take(filtro.TamanoPagina)
                .Select(n => new AvisoPersonal(n.IdNotificacion, n.Tipo, n.Asunto, n.Mensaje, n.Canal,
                    n.Estado, n.FechaEnvio, n.FechaCreacion, n.EntidadReferencia == TiposAlerta.Prestamo
                        ? n.IdReferencia
                        : (from r in db.Restriccion
                           let detalle = r.IdDetalleDevolucionNavigation
                           where r.IdRestriccion == n.IdReferencia && detalle != null
                               && detalle.IdDetallePrestamoNavigation.IdPrestamo == detalle.IdDevolucionNavigation.IdPrestamo
                               && detalle.IdDevolucionNavigation.IdPrestamoNavigation.IdPersonaPrestatario == idPersona
                           select (int?)detalle!.IdDevolucionNavigation.IdPrestamo).FirstOrDefault()))
                .ToListAsync(ct);
            return new AvisosPersonales(new(avisos, filtro.Pagina, filtro.TamanoPagina, total), noLeidas);
        });

    public Task<int> ContarNoLeidasAsync(int idPersona, CancellationToken ct) =>
        conexion.ConsultarAsync(() => Visibles(idPersona).CountAsync(n => n.Estado == EntregaAlerta.Enviada, ct));

    public Task<ResultadoAlerta> MarcarLeidaAsync(int idPersona, int idNotificacion, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var aviso = Visibles(idPersona).Where(n => n.IdNotificacion == idNotificacion);
            return await MarcarAsync(aviso, ct) > 0 || await aviso.AnyAsync(n => n.Estado == EntregaAlerta.Leida, ct)
                ? ResultadoAlerta.Correcto : ResultadoAlerta.NoEncontrada;
        });

    public Task<int> MarcarLeidasAsync(int idPersona, CancellationToken ct) =>
        conexion.ConsultarAsync(() => MarcarAsync(Visibles(idPersona), ct));

    public Task<ListadoAlertas> AdministrativasAsync(FiltroAlertas filtro, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var consulta = AlertasDelModulo();
            var rango = new RangoCalendario(filtro.Desde, filtro.Hasta);
            if (rango.Inicio is { } inicio)
                consulta = consulta.Where(n => n.FechaCreacion >= inicio);
            if (rango.FinExclusivo is { } fin)
                consulta = consulta.Where(n => n.FechaCreacion < fin);
            if (filtro.Canal is { Length: > 0 } canal)
                consulta = consulta.Where(n => n.Canal == canal);
            if (filtro.Tipo is { Length: > 0 } tipo)
                consulta = consulta.Where(n => n.Tipo == tipo);

            var indicadores = await consulta.GroupBy(_ => 1).Select(g => new IndicadoresAlertas(
                g.Count(n => n.Estado == EntregaAlerta.Pendiente), g.Count(n => n.Estado == EntregaAlerta.Enviada),
                g.Count(n => n.Estado == EntregaAlerta.Fallida), g.Count(n => n.Estado == EntregaAlerta.Leida)))
                .FirstOrDefaultAsync(ct) ?? new(0, 0, 0, 0);
            if (filtro.Estado is { Length: > 0 } estado)
                consulta = consulta.Where(n => n.Estado == estado);

            var total = await consulta.CountAsync(ct);
            var alertas = await consulta.OrderByDescending(n => n.FechaCreacion).ThenByDescending(n => n.IdNotificacion)
                .Skip((filtro.Pagina - 1) * filtro.TamanoPagina).Take(filtro.TamanoPagina)
                .Select(n => new AlertaAdministrativa(n.IdNotificacion, n.IdPersonaDestino!.Value,
                    n.IdPersonaDestinoNavigation == null ? null : n.IdPersonaDestinoNavigation.Nombres + " " + n.IdPersonaDestinoNavigation.Apellidos,
                    n.Tipo, n.Asunto, n.Mensaje, n.Canal, n.Estado, n.Intentos, n.FechaCreacion, n.FechaEnvio,
                    n.EntidadReferencia!, n.IdReferencia!.Value)).ToListAsync(ct);
            return new ListadoAlertas(new(alertas, filtro.Pagina, filtro.TamanoPagina, total), indicadores);
        });

    public Task<ResultadoReenvio> ReenviarAsync(int idNotificacion, DateTime ahora, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            var alerta = AlertasDelModulo().Where(n => n.IdNotificacion == idNotificacion);
            // En Sistema la entrega es la propia transición confirmada que publica la fila en el centro personal.
            var actualizadas = await alerta.Where(n => n.Estado == EntregaAlerta.Fallida && n.Canal == EntregaAlerta.Sistema
                    && n.Intentos < int.MaxValue)
                .ExecuteUpdateAsync(cambios => cambios
                    .SetProperty(n => n.Intentos, n => n.Intentos + 1)
                    .SetProperty(n => n.FechaEnvio, ahora)
                    .SetProperty(n => n.Estado, EntregaAlerta.Enviada), ct);
            if (actualizadas == 1)
            {
                var envio = await alerta.Select(n => new EstadoEnvio(n.Estado, n.Intentos, n.FechaEnvio)).SingleAsync(ct);
                await transaccion.CommitAsync(ct);
                return new ResultadoReenvio(ResultadoAlerta.Correcto, envio);
            }

            var actual = await alerta.Select(n => new { n.Estado, n.Canal }).SingleOrDefaultAsync(ct);
            return actual switch
            {
                null => new ResultadoReenvio(ResultadoAlerta.NoEncontrada),
                { Estado: EntregaAlerta.Fallida, Canal: not EntregaAlerta.Sistema } => new(ResultadoAlerta.SinProveedor),
                _ => new(ResultadoAlerta.Conflicto)
            };
        });

    public Task<GeneracionAlertas> GenerarPrestamosAsync(
        int? idPrestamo, DateTime ahora, DateTime horizonte, CancellationToken ct) =>
        GenerarAsync(async () =>
        {
            if (idPrestamo is int id && !await db.Prestamo.AnyAsync(p => p.IdPrestamo == id, ct))
                return new(ResultadoAlerta.NoEncontrada);

            var candidatos = await (
                from prestamo in db.Prestamo.AsNoTracking()
                where (idPrestamo == null || prestamo.IdPrestamo == idPrestamo)
                    && prestamo.FechaPrestamo <= ahora && prestamo.FechaDevolucionPrevista <= horizonte
                    && db.Pendientes().Any(d => d.IdPrestamo == prestamo.IdPrestamo)
                let vencido = prestamo.FechaDevolucionPrevista < ahora
                let tipo = vencido ? TiposAlerta.Vencimiento : TiposAlerta.Proxima
                where !db.Notificacion.Any(n => n.IdPersonaDestino == prestamo.IdPersonaPrestatario
                    && n.EntidadReferencia == TiposAlerta.Prestamo && n.IdReferencia == prestamo.IdPrestamo
                    && (n.Tipo == tipo || (n.Tipo == TiposAlerta.Devolucion &&
                        (n.FechaCreacion > prestamo.FechaDevolucionPrevista) == vencido)))
                orderby prestamo.IdPrestamo
                select new { prestamo.IdPrestamo, prestamo.IdPersonaPrestatario, prestamo.FechaDevolucionPrevista, Tipo = tipo })
                .ToListAsync(ct);
            foreach (var candidato in candidatos)
            {
                var vencido = candidato.Tipo == TiposAlerta.Vencimiento;
                var asunto = vencido ? "Préstamo vencido" : "Recordatorio de próxima devolución";
                var fecha = candidato.FechaDevolucionPrevista.ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);
                var mensaje = vencido
                    ? $"El préstamo PRE-{candidato.IdPrestamo:D6} venció el {fecha} y tiene ejemplares pendientes. Acércate a biblioteca para devolverlos."
                    : $"La devolución del préstamo PRE-{candidato.IdPrestamo:D6} está prevista para el {fecha}. Revisa los ejemplares pendientes.";
                db.Notificacion.Add(Aviso(candidato.IdPersonaPrestatario, candidato.Tipo, TiposAlerta.Prestamo,
                    candidato.IdPrestamo, asunto, mensaje, ahora));
            }

            return new(ResultadoAlerta.Correcto, candidatos.Count);
        }, ct);

    public Task<GeneracionAlertas> GenerarRestriccionAsync(int idRestriccion, DateTime ahora, CancellationToken ct) =>
        GenerarAsync(async () =>
        {
            var restriccion = await db.Restriccion.AsNoTracking().Where(r => r.IdRestriccion == idRestriccion)
                .Select(r => new { r.IdPersona, r.Estado, r.FechaInicio, r.FechaFin }).SingleOrDefaultAsync(ct);
            if (restriccion is null)
                return new(ResultadoAlerta.NoEncontrada);
            if (restriccion.Estado != "Vigente" || restriccion.FechaInicio > ahora || restriccion.FechaFin <= ahora)
                return new(ResultadoAlerta.RestriccionNoVigente);
            if (await db.Notificacion.AnyAsync(n => n.IdPersonaDestino == restriccion.IdPersona && n.Tipo == TiposAlerta.Restriccion
                    && n.EntidadReferencia == TiposAlerta.EntidadRestriccion && n.IdReferencia == idRestriccion, ct))
                return new(ResultadoAlerta.Correcto);

            db.Notificacion.Add(Aviso(restriccion.IdPersona, TiposAlerta.Restriccion, TiposAlerta.EntidadRestriccion,
                idRestriccion, "Restricción de préstamo vigente",
                $"La restricción de biblioteca #{idRestriccion} está vigente. Consulta en biblioteca su alcance y duración.", ahora));
            return new(ResultadoAlerta.Correcto, 1);
        }, ct);

    private IQueryable<Notificacion> AlertasDelModulo() =>
        db.Notificacion.AsNoTracking().Where(n => n.IdPersonaDestino != null && n.IdReferencia != null &&
            ((n.EntidadReferencia == TiposAlerta.Prestamo
                && (n.Tipo == TiposAlerta.Devolucion || n.Tipo == TiposAlerta.Proxima || n.Tipo == TiposAlerta.Vencimiento)
                && db.Prestamo.Any(p => p.IdPrestamo == n.IdReferencia && p.IdPersonaPrestatario == n.IdPersonaDestino))
            || (n.EntidadReferencia == TiposAlerta.EntidadRestriccion && n.Tipo == TiposAlerta.Restriccion
                && db.Restriccion.Any(r => r.IdRestriccion == n.IdReferencia && r.IdPersona == n.IdPersonaDestino))));

    private IQueryable<Notificacion> Visibles(int idPersona) =>
        AlertasDelModulo().Where(n => n.IdPersonaDestino == idPersona
            && (n.Estado == EntregaAlerta.Enviada || n.Estado == EntregaAlerta.Leida));

    private static Task<int> MarcarAsync(IQueryable<Notificacion> avisos, CancellationToken ct) =>
        avisos.Where(n => n.Estado == EntregaAlerta.Enviada)
            .ExecuteUpdateAsync(cambios => cambios.SetProperty(n => n.Estado, EntregaAlerta.Leida), ct);

    private static Notificacion Aviso(int idPersona, string tipo, string entidad, int idReferencia,
        string asunto, string mensaje, DateTime ahora) =>
        new()
        {
            IdPersonaDestino = idPersona, Tipo = tipo, EntidadReferencia = entidad, IdReferencia = idReferencia,
            Asunto = asunto, Mensaje = mensaje, Canal = EntregaAlerta.Sistema,
            Estado = EntregaAlerta.Enviada, FechaCreacion = ahora, FechaEnvio = ahora, Intentos = 1
        };

    private Task<GeneracionAlertas> GenerarAsync(Func<Task<GeneracionAlertas>> preparar, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await using var comando = db.Database.GetDbConnection().CreateCommand();
            comando.Transaction = transaccion.GetDbTransaction();
            comando.CommandType = CommandType.Text;
            comando.CommandText = """
                DECLARE @resultado int;
                EXEC @resultado = sys.sp_getapplock @Resource = N'Estrella.CU07.Generacion',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
                SELECT @resultado;
                """;
            var bloqueo = (int)(await comando.ExecuteScalarAsync(ct) ?? -999);
            if (bloqueo is -1 or -2 or -3)
            {
                ct.ThrowIfCancellationRequested();
                return new GeneracionAlertas(ResultadoAlerta.Conflicto);
            }
            if (bloqueo < 0)
                throw new DatosNoDisponiblesException();

            var resultado = await preparar();
            if (resultado.Generadas > 0)
                await db.SaveChangesAsync(ct);

            await transaccion.CommitAsync(ct);
            return resultado;
        });
}
