using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Calificaciones;

public record LineaBoleta(int IdMateria, string Materia, decimal Nota, int Faltas, int Atrasos)
{
    public string Estado => Nota >= FilaRendimiento.MinimoAprobacion ? "Aprobado" : "Reprobado";
}

public record VistaBoleta(string Estudiante, string Grupo, int Gestion, string Periodo, List<LineaBoleta> Materias)
{
    public decimal Promedio => Math.Round(Materias.Average(m => m.Nota), 2, MidpointRounding.AwayFromZero);
}

public class EmisionBoletaService(GestionEscolarContext db, UsuarioActual usuario, AuditoriaService auditoria, IReloj reloj)
{
    public Task<List<ItemSeleccion>> PeriodosAsync(CancellationToken ct)
    {
        ExigirSecretaria();
        return db.Periodos.AsNoTracking().Where(p => p.Estado == "Cerrado")
            .OrderByDescending(p => p.IdGestion).ThenByDescending(p => p.Numero)
            .Select(p => new ItemSeleccion(p.IdPeriodo, p.Nombre + " · " + p.FechaInicio.Year)).ToListAsync(ct);
    }

    public async Task<List<ItemSeleccion>> EstudiantesAsync(int idPeriodo, CancellationToken ct)
    {
        ExigirSecretaria();
        var periodo = await PeriodoCerradoAsync(idPeriodo, ct);
        return await db.Inscripciones.AsNoTracking().Where(i => i.IdGestion == periodo.IdGestion
                && (i.Estado == "Activa" || i.Estado == "Retirada"))
            .OrderBy(i => i.Paralelo.Curso.Grado).ThenBy(i => i.Paralelo.Letra).ThenBy(i => i.Estudiante.Persona.Apellidos)
            .Select(i => new ItemSeleccion(i.IdInscripcion, i.Paralelo.Curso.Nombre + " " + i.Paralelo.Letra
                + " · " + i.Estudiante.Persona.Apellidos + ", " + i.Estudiante.Persona.Nombres)).ToListAsync(ct);
    }

    public async Task<VistaBoleta> ConsultarAsync(int idPeriodo, int idInscripcion, CancellationToken ct)
    {
        ExigirSecretaria();
        var periodo = await PeriodoCerradoAsync(idPeriodo, ct);
        var inscripcion = await db.Inscripciones.AsNoTracking().Where(i => i.IdInscripcion == idInscripcion
                && i.IdGestion == periodo.IdGestion && (i.Estado == "Activa" || i.Estado == "Retirada"))
            .Select(i => new
            {
                i.Estudiante.Persona.Apellidos, i.Estudiante.Persona.Nombres, i.Gestion.Anio,
                Grupo = i.Paralelo.Curso.Nombre + " " + i.Paralelo.Letra
            }).SingleOrDefaultAsync(ct) ?? throw new ErrorNegocio("El estudiante no tiene una inscripción válida para ese periodo.");

        var notas = await (from p in db.PromediosMateriaPeriodo.AsNoTracking()
                           join m in db.Materias.AsNoTracking() on p.IdMateria equals m.IdMateria
                           where p.IdPeriodo == idPeriodo && p.IdInscripcion == idInscripcion && p.Promedio != null
                           orderby m.Nombre
                           select new { p.IdMateria, Materia = m.Nombre, Nota = p.Promedio!.Value }).ToListAsync(ct);
        if (notas.Count == 0) throw new ErrorNegocio("El estudiante no tiene calificaciones publicadas para el periodo.");

        var asistencia = await db.Asistencias.AsNoTracking().Where(a => a.IdInscripcion == idInscripcion
                && a.SesionClase.Fecha >= periodo.FechaInicio && a.SesionClase.Fecha <= periodo.FechaFin
                && a.SesionClase.Estado != "Anulada")
            .GroupBy(a => a.SesionClase.Bloque.AsignacionDocente.IdMateria)
            .Select(g => new { IdMateria = g.Key, Faltas = g.Count(a => a.Estado == "Falta"), Atrasos = g.Count(a => a.Estado == "Atraso") })
            .ToDictionaryAsync(a => a.IdMateria, ct);

        var materias = notas.Select(n =>
        {
            var total = asistencia.GetValueOrDefault(n.IdMateria);
            return new LineaBoleta(n.IdMateria, n.Materia, n.Nota, total?.Faltas ?? 0, total?.Atrasos ?? 0);
        }).ToList();
        return new VistaBoleta($"{inscripcion.Apellidos}, {inscripcion.Nombres}", inscripcion.Grupo, inscripcion.Anio, periodo.Nombre, materias);
    }

    public async Task<(VistaBoleta Vista, Boleta Emision)> EmitirAsync(int idPeriodo, int idInscripcion, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var vista = await ConsultarAsync(idPeriodo, idInscripcion, ct);
        var yaEmitida = await db.Boletas.AnyAsync(b => b.IdPeriodo == idPeriodo && b.IdInscripcion == idInscripcion, ct);
        var emision = new Boleta
        {
            IdInscripcion = idInscripcion, IdPeriodo = idPeriodo, IdUsuarioEmite = usuario.IdUsuario,
            FechaEmision = reloj.Ahora, EsCopia = yaEmitida, PromedioGeneral = vista.Promedio,
            Detalles = vista.Materias.Select(m => new DetalleBoleta
            {
                IdMateria = m.IdMateria, NotaFinal = m.Nota, EstadoMateria = m.Estado, Faltas = m.Faltas, Atrasos = m.Atrasos
            }).ToList()
        };
        db.Boletas.Add(emision);
        await db.SaveChangesAsync(ct);
        auditoria.Registrar(usuario.IdUsuario, "Crear", "Boleta", emision.IdBoleta);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return (vista, emision);
    }

    private async Task<Periodo> PeriodoCerradoAsync(int idPeriodo, CancellationToken ct) =>
        await db.Periodos.AsNoTracking().SingleOrDefaultAsync(p => p.IdPeriodo == idPeriodo && p.Estado == "Cerrado", ct)
            ?? throw new ErrorNegocio("Seleccione un periodo cerrado para emitir la boleta.");

    private void ExigirSecretaria()
    {
        if (!usuario.EsSecretaria) throw new ErrorNegocio("Solo Secretaría puede emitir boletas.");
    }
}
