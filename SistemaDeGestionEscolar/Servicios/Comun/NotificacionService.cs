using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Seguridad;

namespace SistemaDeGestionEscolar.Servicios.Comun;

/// <summary>
/// Notificaciones internas (canal 'Sistema'). Solo agrega al contexto; el llamador guarda
/// dentro de su propia transacción.
/// </summary>
public class NotificacionService(GestionEscolarContext db, IReloj reloj)
{
    public void Crear(int? idPersonaDestino, string tipo, string asunto, string mensaje,
        string? entidadReferencia = null, int? idReferencia = null)
    {
        if (idPersonaDestino is null) return;
        db.Notificaciones.Add(new Notificacion
        {
            IdPersonaDestino = idPersonaDestino,
            Tipo = tipo,
            Asunto = Formato.Recortar(asunto, 150),
            Mensaje = Formato.Recortar(mensaje, 1000),
            Canal = "Sistema",
            FechaCreacion = reloj.Ahora,
            Estado = "Pendiente",
            Intentos = 0,
            EntidadReferencia = entidadReferencia,
            IdReferencia = idReferencia
        });
    }

    /// <summary>Personas de los usuarios activos con rol Director.</summary>
    public Task<List<int>> PersonasDirectoresAsync(CancellationToken ct = default) =>
        db.Usuarios.Where(u => u.Estado == "Activo" && u.Rol.Nombre == Politicas.RolDirector && u.IdPersona != null)
            .Select(u => u.IdPersona!.Value).Distinct().ToListAsync(ct);

    public async Task NotificarDirectoresAsync(string tipo, string asunto, string mensaje,
        string? entidadReferencia = null, int? idReferencia = null, CancellationToken ct = default)
    {
        foreach (var idPersona in await PersonasDirectoresAsync(ct))
            Crear(idPersona, tipo, asunto, mensaje, entidadReferencia, idReferencia);
    }

    public async Task NotificarUsuarioAsync(int idUsuario, string tipo, string asunto, string mensaje,
        string? entidadReferencia = null, int? idReferencia = null, CancellationToken ct = default)
    {
        var idPersona = await db.Usuarios.Where(u => u.IdUsuario == idUsuario).Select(u => u.IdPersona).FirstOrDefaultAsync(ct);
        Crear(idPersona, tipo, asunto, mensaje, entidadReferencia, idReferencia);
    }
}
