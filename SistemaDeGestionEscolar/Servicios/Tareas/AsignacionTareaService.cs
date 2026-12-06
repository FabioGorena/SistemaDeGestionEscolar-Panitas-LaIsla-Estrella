using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Tareas;

public record TareaEntrada(int IdAsignacion, string? Titulo, string? Descripcion, DateTime? FechaEntrega, bool EsCalificada);

public record TareaPublicada(int IdTarea, int IdAsignacion, string Curso);

public record TareaVista(int IdTarea, int IdAsignacion, string Titulo, string? Descripcion, DateTime FechaPublicacion,
    DateTime FechaEntrega, bool EsCalificada, string Estado, bool PuedeModificar, int? IdArchivo, string? NombreArchivo, int Entregas);

/// <summary>UC3 - Asignar tarea (incluye publicar en varios cursos, editar y anular).</summary>
public class AsignacionTareaService(
    GestionEscolarContext db,
    ContextoAcademicoService contexto,
    IAlmacenArchivos almacen,
    AuditoriaService auditoria,
    NotificacionService notificaciones,
    IReloj reloj)
{
    public static readonly string[] ExtensionesPermitidas = ["pdf", "docx", "jpg", "jpeg", "png"];
    public const int MaxTitulo = 150;
    public const int MaxDescripcion = 1000;

    // ---------- Publicar ----------

    public async Task<List<TareaPublicada>> PublicarAsync(int idUsuario, int idPersona, TareaEntrada entrada,
        IReadOnlyCollection<int> otrasAsignaciones, IFormFile? adjunto, CancellationToken ct = default)
    {
        var propias = await contexto.RequerirAsignacionesAsync(idPersona, ct);
        var ids = new[] { entrada.IdAsignacion }.Concat(otrasAsignaciones).Distinct().ToList();
        var destinos = new List<AsignacionInfo>();
        foreach (var id in ids)
            destinos.Add(propias.FirstOrDefault(a => a.IdAsignacionDocente == id)
                ?? throw new ErrorNegocio("No dicta una de las materias seleccionadas, por lo que no puede asignarles tareas."));

        var (titulo, descripcion, fechaEntrega) = Validar(entrada);

        ArchivoGuardado? guardado = null;
        if (adjunto is { Length: > 0 })
            guardado = await almacen.GuardarAsync(adjunto, "tareas", ExtensionesPermitidas, ct);

        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var ahora = reloj.Ahora;
            var resultado = new List<TareaPublicada>();
            foreach (var destino in destinos)
            {
                var tarea = new Tarea
                {
                    IdAsignacionDocente = destino.IdAsignacionDocente,
                    Titulo = titulo,
                    Descripcion = descripcion,
                    FechaPublicacion = ahora,
                    FechaEntrega = fechaEntrega,
                    EsCalificada = entrada.EsCalificada,
                    Estado = "Publicada"
                };
                db.Tareas.Add(tarea);
                await db.SaveChangesAsync(ct); // se necesita el id de la tarea

                if (guardado is not null)
                    db.ArchivosAdjuntos.Add(new ArchivoAdjunto
                    {
                        IdTarea = tarea.IdTarea,
                        Nombre = guardado.Nombre,
                        Formato = guardado.Formato,
                        TamanoBytes = guardado.TamanoBytes,
                        Ruta = guardado.RutaRelativa,
                        FechaSubida = ahora
                    });

                var inscritos = await db.Inscripciones.Where(i => i.IdParalelo == destino.IdParalelo
                    && i.IdGestion == destino.IdGestion && i.Estado == "Activa").Select(i => i.IdInscripcion).ToListAsync(ct);
                foreach (var idInscripcion in inscritos)
                    db.EntregasTareas.Add(new EntregaTarea { IdTarea = tarea.IdTarea, IdInscripcion = idInscripcion, EstadoEntrega = "Pendiente" });

                auditoria.Registrar(idUsuario, "Crear", "Tarea", tarea.IdTarea, motivo: $"Tarea publicada en {destino.Etiqueta}");
                await db.SaveChangesAsync(ct);
                resultado.Add(new TareaPublicada(tarea.IdTarea, destino.IdAsignacionDocente, destino.Etiqueta));
            }
            await tx.CommitAsync(ct);
            return resultado;
        }
        catch
        {
            if (guardado is not null) almacen.EliminarSiExiste(guardado.RutaRelativa);
            throw;
        }
    }

    // ---------- Lista del curso ----------

    public async Task<List<TareaVista>> ListarAsync(int idPersona, int idAsignacion, CancellationToken ct = default)
    {
        await contexto.AsignacionPropiaAsync(idPersona, idAsignacion, ct);
        var ahora = reloj.Ahora;
        var filas = await db.Tareas.AsNoTracking().Where(t => t.IdAsignacionDocente == idAsignacion)
            .OrderByDescending(t => t.FechaPublicacion).ThenByDescending(t => t.IdTarea)
            .Select(t => new
            {
                t.IdTarea, t.Titulo, t.Descripcion, t.FechaPublicacion, t.FechaEntrega, t.EsCalificada, t.Estado,
                Archivo = db.ArchivosAdjuntos.Where(a => a.IdTarea == t.IdTarea).OrderByDescending(a => a.IdArchivo)
                    .Select(a => new { a.IdArchivo, a.Nombre }).FirstOrDefault(),
                Entregas = db.EntregasTareas.Count(e => e.IdTarea == t.IdTarea)
            }).ToListAsync(ct);
        return filas.Select(f => new TareaVista(f.IdTarea, idAsignacion, f.Titulo, f.Descripcion, f.FechaPublicacion, f.FechaEntrega,
            f.EsCalificada, f.Estado, f.Estado == "Publicada" && f.FechaEntrega > ahora,
            f.Archivo?.IdArchivo, f.Archivo?.Nombre, f.Entregas)).ToList();
    }

    public async Task<(TareaVista Tarea, AsignacionInfo Asignacion)> ObtenerAsync(int idPersona, int idTarea, CancellationToken ct = default)
    {
        var tarea = await CargarPropiaAsync(idPersona, idTarea, ct);
        var asignacion = await contexto.AsignacionPropiaAsync(idPersona, tarea.IdAsignacionDocente, ct);
        var lista = await ListarAsync(idPersona, tarea.IdAsignacionDocente, ct);
        return (lista.First(t => t.IdTarea == idTarea), asignacion);
    }

    // ---------- Editar y anular (8.a) ----------

    public async Task EditarAsync(int idUsuario, int idPersona, int idTarea, TareaEntrada entrada, CancellationToken ct = default)
    {
        var tarea = await CargarPropiaAsync(idPersona, idTarea, ct);
        ExigirModificable(tarea);
        var (titulo, descripcion, fechaEntrega) = Validar(entrada);

        var cambios = new List<(string Campo, string? Antes, string? Despues)>();
        if (tarea.Titulo != titulo) cambios.Add(("titulo", tarea.Titulo, titulo));
        if ((tarea.Descripcion ?? "") != (descripcion ?? "")) cambios.Add(("descripcion", tarea.Descripcion, descripcion));
        if (tarea.FechaEntrega != fechaEntrega) cambios.Add(("fechaEntrega", Formato.FechaHora(tarea.FechaEntrega), Formato.FechaHora(fechaEntrega)));
        if (tarea.EsCalificada != entrada.EsCalificada) cambios.Add(("esCalificada", tarea.EsCalificada ? "Sí" : "No", entrada.EsCalificada ? "Sí" : "No"));
        if (cambios.Count == 0) throw new ErrorNegocio("No hay cambios que guardar.");

        var asignacion = await contexto.AsignacionPropiaAsync(idPersona, tarea.IdAsignacionDocente, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        tarea.Titulo = titulo;
        tarea.Descripcion = descripcion;
        tarea.FechaEntrega = fechaEntrega;
        tarea.EsCalificada = entrada.EsCalificada;
        foreach (var c in cambios)
            auditoria.Registrar(idUsuario, "Modificar", "Tarea", tarea.IdTarea, c.Campo, c.Antes, c.Despues);
        await NotificarEstudiantesAsync(asignacion, tarea, "TareaModificada", "Tarea modificada",
            $"Se modificó la tarea \"{titulo}\" de {asignacion.Materia}. Fecha de entrega: {Formato.FechaHora(fechaEntrega)}.", ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task AnularAsync(int idUsuario, int idPersona, int idTarea, CancellationToken ct = default)
    {
        var tarea = await CargarPropiaAsync(idPersona, idTarea, ct);
        ExigirModificable(tarea);
        var asignacion = await contexto.AsignacionPropiaAsync(idPersona, tarea.IdAsignacionDocente, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        tarea.Estado = "Anulada";
        auditoria.Registrar(idUsuario, "Anular", "Tarea", tarea.IdTarea, "estado", "Publicada", "Anulada");
        await NotificarEstudiantesAsync(asignacion, tarea, "TareaAnulada", "Tarea anulada",
            $"Se anuló la tarea \"{tarea.Titulo}\" de {asignacion.Materia}.", ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    // ---------- Descarga del adjunto ----------

    public async Task<AdjuntoDescarga?> ObtenerAdjuntoAsync(int idPersona, int idArchivo, CancellationToken ct = default)
    {
        var archivo = await db.ArchivosAdjuntos.AsNoTracking().FirstOrDefaultAsync(a => a.IdArchivo == idArchivo && a.IdTarea != null, ct);
        if (archivo is null) return null;
        var tarea = await CargarPropiaAsync(idPersona, archivo.IdTarea!.Value, ct);
        _ = tarea;
        var flujo = almacen.Abrir(archivo.Ruta);
        return flujo is null ? null : new AdjuntoDescarga(flujo, archivo.Nombre, Formato.TipoContenido(archivo.Formato));
    }

    // ---------- Auxiliares ----------

    private (string Titulo, string? Descripcion, DateTime FechaEntrega) Validar(TareaEntrada entrada)
    {
        var titulo = (entrada.Titulo ?? string.Empty).Trim();
        if (titulo.Length == 0) throw new ErrorNegocio("El título es obligatorio.");
        if (titulo.Length > MaxTitulo) throw new ErrorNegocio($"El título no puede superar los {MaxTitulo} caracteres.");
        var descripcion = string.IsNullOrWhiteSpace(entrada.Descripcion) ? null : entrada.Descripcion.Trim();
        if (descripcion is { Length: > MaxDescripcion })
            throw new ErrorNegocio($"La descripción no puede superar los {MaxDescripcion} caracteres.");
        if (entrada.FechaEntrega is null) throw new ErrorNegocio("La fecha y hora de entrega es obligatoria.");
        var fecha = entrada.FechaEntrega.Value;
        fecha = new DateTime(fecha.Ticks - fecha.Ticks % TimeSpan.TicksPerSecond);
        if (fecha <= reloj.Ahora)
            throw new ErrorNegocio($"La fecha de entrega debe ser posterior a la fecha y hora actual ({Formato.FechaHora(reloj.Ahora)}).");
        return (titulo, descripcion, fecha);
    }

    private void ExigirModificable(Tarea tarea)
    {
        if (tarea.Estado != "Publicada") throw new ErrorNegocio("Solo se pueden editar o anular tareas en estado Publicada.");
        if (tarea.FechaEntrega <= reloj.Ahora) throw new ErrorNegocio("La fecha de entrega ya llegó: la tarea no se puede editar ni anular.");
    }

    private async Task<Tarea> CargarPropiaAsync(int idPersona, int idTarea, CancellationToken ct)
    {
        var tarea = await db.Tareas.FirstOrDefaultAsync(t => t.IdTarea == idTarea, ct)
            ?? throw new ErrorNegocio("La tarea no existe.");
        await contexto.AsignacionPropiaAsync(idPersona, tarea.IdAsignacionDocente, ct);
        return tarea;
    }

    private async Task NotificarEstudiantesAsync(AsignacionInfo asignacion, Tarea tarea, string tipo, string asunto, string mensaje, CancellationToken ct)
    {
        var estudiantes = await db.Inscripciones.Where(i => i.IdParalelo == asignacion.IdParalelo
            && i.IdGestion == asignacion.IdGestion && i.Estado == "Activa").Select(i => i.IdEstudiante).ToListAsync(ct);
        foreach (var idEstudiante in estudiantes)
            notificaciones.Crear(idEstudiante, tipo, asunto, mensaje, "Tarea", tarea.IdTarea);
    }
}
