using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Asistencia;

/// <summary>
/// Contrato de UC12 (Notificar faltas o atrasos recurrentes). UC6 lo invoca cuando un estudiante
/// supera el límite mensual de faltas o atrasos sin justificar.
/// </summary>
public interface INotificadorFaltasRecurrentes
{
    Task NotificarAsync(int idInscripcion, int anio, int mes, int faltas, int atrasos, CancellationToken ct = default);
}

/// <summary>
/// IMPLEMENTACIÓN PROVISIONAL de UC12. Santi la reemplaza por la definitiva (correo, contacto pendiente,
/// reintentos...): basta registrar otra clase que implemente <see cref="INotificadorFaltasRecurrentes"/>
/// en Program.cs en lugar de esta.
/// Inserta una Notificacion 'FaltasRecurrentes' (canal Sistema) al tutor de contacto principal y a los
/// Directores, sin repetir si ya existe una del mismo tipo para esa inscripción en el mismo mes.
/// </summary>
public class NotificadorFaltasRecurrentesProvisional(
    GestionEscolarContext db,
    NotificacionService notificaciones,
    IReloj reloj) : INotificadorFaltasRecurrentes
{
    public const string Tipo = "FaltasRecurrentes";

    public async Task NotificarAsync(int idInscripcion, int anio, int mes, int faltas, int atrasos, CancellationToken ct = default)
    {
        var inicioMes = new DateTime(reloj.Ahora.Year, reloj.Ahora.Month, 1);
        var yaNotificado = await db.Notificaciones.AnyAsync(n => n.Tipo == Tipo && n.EntidadReferencia == "Inscripcion"
            && n.IdReferencia == idInscripcion && n.FechaCreacion >= inicioMes && n.FechaCreacion < inicioMes.AddMonths(1), ct);
        if (yaNotificado) return;

        var datos = await db.Inscripciones.AsNoTracking().Where(i => i.IdInscripcion == idInscripcion)
            .Select(i => new
            {
                Estudiante = i.Estudiante.Persona.Nombres + " " + i.Estudiante.Persona.Apellidos,
                Curso = i.Paralelo.Curso.Nombre + " " + i.Paralelo.Letra,
                i.IdEstudiante
            }).FirstOrDefaultAsync(ct);
        if (datos is null) return;

        var asunto = $"Faltas recurrentes de {datos.Estudiante}";
        var mensaje = $"{datos.Estudiante} ({datos.Curso}) acumula {faltas} falta(s) y {atrasos} atraso(s) sin justificar " +
                      $"en {mes:00}/{anio}. Comuníquese con dirección.";

        var tutores = await db.EstudiantesTutores.Where(t => t.IdEstudiante == datos.IdEstudiante && t.EsContactoPrincipal)
            .Select(t => t.IdTutor).ToListAsync(ct);
        foreach (var idTutor in tutores)
            notificaciones.Crear(idTutor, Tipo, asunto, mensaje, "Inscripcion", idInscripcion);
        await notificaciones.NotificarDirectoresAsync(Tipo, asunto, mensaje, "Inscripcion", idInscripcion, ct);
        await db.SaveChangesAsync(ct);
    }
}
