using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;

namespace SistemaDeGestionEscolar.Servicios.Comun;

/// <summary>
/// Agrega filas a la tabla Auditoria. Solo inserta: la aplicación nunca edita ni elimina el historial.
/// No guarda por sí mismo; el llamador confirma con SaveChanges dentro de su transacción.
/// </summary>
public class AuditoriaService(GestionEscolarContext db, IReloj reloj)
{
    public void Registrar(int idUsuario, string accion, string entidad, int idRegistro,
        string? campo = null, string? valorAnterior = null, string? valorNuevo = null, string? motivo = null)
    {
        db.Auditorias.Add(new Auditoria
        {
            IdUsuario = idUsuario,
            FechaHora = reloj.Ahora,
            Accion = accion,
            Entidad = entidad,
            IdRegistro = idRegistro,
            Campo = campo,
            ValorAnterior = valorAnterior is null ? null : Formato.Recortar(valorAnterior, 400),
            ValorNuevo = valorNuevo is null ? null : Formato.Recortar(valorNuevo, 400),
            Motivo = motivo is null ? null : Formato.Recortar(motivo, 400)
        });
    }
}
