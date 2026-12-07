using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using SistemaDeGestionEscolar.Datos.Entidades;

namespace SistemaDeGestionEscolar.Datos;

/// <summary>
/// Contexto de EF Core mapeado al esquema existente de GestionEscolar3Grupos.
/// No se usan migraciones: el script SQL es la fuente de verdad del esquema.
/// Las propiedades de las entidades están en PascalCase y las columnas del script en camelCase
/// (la regla de nombres está en <see cref="UsarNombresDeColumnaCamelCase"/>).
/// </summary>
public class GestionEscolarContext(DbContextOptions<GestionEscolarContext> opciones) : DbContext(opciones)
{
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Persona> Personas => Set<Persona>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Docente> Docentes => Set<Docente>();
    public DbSet<Espacio> Espacios => Set<Espacio>();
    public DbSet<Estudiante> Estudiantes => Set<Estudiante>();
    public DbSet<Tutor> Tutores => Set<Tutor>();
    public DbSet<EstudianteTutor> EstudiantesTutores => Set<EstudianteTutor>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();
    public DbSet<Turno> Turnos => Set<Turno>();
    public DbSet<GestionAcademica> Gestiones => Set<GestionAcademica>();
    public DbSet<Curso> Cursos => Set<Curso>();
    public DbSet<Paralelo> Paralelos => Set<Paralelo>();
    public DbSet<Materia> Materias => Set<Materia>();
    public DbSet<Inscripcion> Inscripciones => Set<Inscripcion>();
    public DbSet<Periodo> Periodos => Set<Periodo>();
    public DbSet<AsignacionDocente> AsignacionesDocentes => Set<AsignacionDocente>();
    public DbSet<BloqueHorario> BloquesHorarios => Set<BloqueHorario>();
    public DbSet<TipoEvaluacion> TiposEvaluacion => Set<TipoEvaluacion>();
    public DbSet<Calificacion> Calificaciones => Set<Calificacion>();
    public DbSet<Tarea> Tareas => Set<Tarea>();
    public DbSet<EntregaTarea> EntregasTareas => Set<EntregaTarea>();
    public DbSet<SesionClase> SesionesClase => Set<SesionClase>();
    public DbSet<AsistenciaEstudiante> Asistencias => Set<AsistenciaEstudiante>();
    public DbSet<Justificacion> Justificaciones => Set<Justificacion>();
    public DbSet<ArchivoAdjunto> ArchivosAdjuntos => Set<ArchivoAdjunto>();
    public DbSet<SolicitudAutorizacion> Solicitudes => Set<SolicitudAutorizacion>();
    public DbSet<ParametroAsistencia> ParametrosAsistencia => Set<ParametroAsistencia>();
    public DbSet<Boleta> Boletas => Set<Boleta>();

    // Vistas (sin clave)
    public DbSet<PromedioMateriaPeriodo> PromediosMateriaPeriodo => Set<PromedioMateriaPeriodo>();
    public DbSet<AsistenciaMensual> AsistenciasMensuales => Set<AsistenciaMensual>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // ---- Tablas y claves ----
        mb.Entity<Rol>(e => { e.ToTable("Rol"); e.HasKey(x => x.IdRol); });
        mb.Entity<Persona>(e =>
        {
            e.ToTable("Persona"); e.HasKey(x => x.IdPersona);
            e.Property(x => x.Sexo).HasColumnType("char(1)");
            e.Property(x => x.FechaNacimiento).HasColumnType("date");
            e.Property(x => x.FechaRegistro).HasColumnType("datetime2(0)");
            e.Ignore(x => x.NombreCompleto); e.Ignore(x => x.ApellidosNombres);
        });
        mb.Entity<Usuario>(e =>
        {
            e.ToTable("Usuario"); e.HasKey(x => x.IdUsuario);
            e.HasOne(x => x.Persona).WithMany().HasForeignKey(x => x.IdPersona);
            e.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.IdRol);
        });
        mb.Entity<Docente>(e =>
        {
            e.ToTable("Docente"); e.HasKey(x => x.IdPersona);
            e.HasOne(x => x.Persona).WithOne().HasForeignKey<Docente>(x => x.IdPersona);
        });
        mb.Entity<Espacio>(e => { e.ToTable("Espacio"); e.HasKey(x => x.IdEspacio); });
        mb.Entity<Estudiante>(e =>
        {
            e.ToTable("Estudiante"); e.HasKey(x => x.IdPersona);
            e.Property(x => x.FechaIngreso).HasColumnType("date");
            e.HasOne(x => x.Persona).WithOne().HasForeignKey<Estudiante>(x => x.IdPersona);
        });
        mb.Entity<Tutor>(e =>
        {
            e.ToTable("Tutor"); e.HasKey(x => x.IdPersona);
            e.HasOne(x => x.Persona).WithOne().HasForeignKey<Tutor>(x => x.IdPersona);
        });
        mb.Entity<EstudianteTutor>(e =>
        {
            e.ToTable("EstudianteTutor"); e.HasKey(x => new { x.IdEstudiante, x.IdTutor });
            e.HasOne(x => x.Estudiante).WithMany().HasForeignKey(x => x.IdEstudiante);
            e.HasOne(x => x.Tutor).WithMany().HasForeignKey(x => x.IdTutor);
        });
        mb.Entity<Notificacion>(e =>
        {
            e.ToTable("Notificacion"); e.HasKey(x => x.IdNotificacion);
            e.Property(x => x.FechaCreacion).HasColumnType("datetime2(0)");
            e.Property(x => x.FechaEnvio).HasColumnType("datetime2(0)");
        });
        mb.Entity<Auditoria>(e =>
        {
            e.ToTable("Auditoria"); e.HasKey(x => x.IdAuditoria);
            e.Property(x => x.FechaHora).HasColumnType("datetime2(0)");
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.IdUsuario);
        });
        mb.Entity<Turno>(e =>
        {
            e.ToTable("Turno"); e.HasKey(x => x.IdTurno);
            e.Property(x => x.HoraInicio).HasColumnType("time(0)");
            e.Property(x => x.HoraFin).HasColumnType("time(0)");
        });
        mb.Entity<GestionAcademica>(e =>
        {
            e.ToTable("GestionAcademica"); e.HasKey(x => x.IdGestion);
            e.Property(x => x.FechaInicio).HasColumnType("date");
            e.Property(x => x.FechaInicioClases).HasColumnType("date");
            e.Property(x => x.FechaFin).HasColumnType("date");
        });
        mb.Entity<Curso>(e => { e.ToTable("Curso"); e.HasKey(x => x.IdCurso); });
        mb.Entity<Paralelo>(e =>
        {
            e.ToTable("Paralelo"); e.HasKey(x => x.IdParalelo);
            e.Property(x => x.Letra).HasColumnType("nchar(1)");
            e.HasOne(x => x.Curso).WithMany().HasForeignKey(x => x.IdCurso);
            e.HasOne(x => x.Turno).WithMany().HasForeignKey(x => x.IdTurno);
        });
        mb.Entity<Materia>(e => { e.ToTable("Materia"); e.HasKey(x => x.IdMateria); });
        mb.Entity<Inscripcion>(e =>
        {
            e.ToTable("Inscripcion"); e.HasKey(x => x.IdInscripcion);
            e.Property(x => x.PagoInicial).HasPrecision(10, 2);
            e.Property(x => x.FechaInscripcion).HasColumnType("datetime2(0)");
            e.Property(x => x.FechaAnulacion).HasColumnType("datetime2(0)");
            e.HasOne(x => x.Estudiante).WithMany().HasForeignKey(x => x.IdEstudiante);
            e.HasOne(x => x.Paralelo).WithMany().HasForeignKey(x => x.IdParalelo);
            e.HasOne(x => x.Gestion).WithMany().HasForeignKey(x => x.IdGestion);
        });
        mb.Entity<Periodo>(e =>
        {
            e.ToTable("Periodo"); e.HasKey(x => x.IdPeriodo);
            e.Property(x => x.FechaInicio).HasColumnType("date");
            e.Property(x => x.FechaFin).HasColumnType("date");
        });
        mb.Entity<AsignacionDocente>(e =>
        {
            e.ToTable("AsignacionDocente"); e.HasKey(x => x.IdAsignacionDocente);
            e.Property(x => x.FechaInicio).HasColumnType("date");
            e.Property(x => x.FechaFin).HasColumnType("date");
            e.HasOne(x => x.Docente).WithMany().HasForeignKey(x => x.IdDocente);
            e.HasOne(x => x.Materia).WithMany().HasForeignKey(x => x.IdMateria);
            e.HasOne(x => x.Paralelo).WithMany().HasForeignKey(x => x.IdParalelo);
            e.HasOne(x => x.Gestion).WithMany().HasForeignKey(x => x.IdGestion);
        });
        mb.Entity<BloqueHorario>(e =>
        {
            e.ToTable("BloqueHorario"); e.HasKey(x => x.IdBloque);
            e.Property(x => x.HoraInicio).HasColumnType("time(0)");
            e.Property(x => x.HoraFin).HasColumnType("time(0)");
            e.HasOne(x => x.AsignacionDocente).WithMany().HasForeignKey(x => x.IdAsignacionDocente);
            e.HasOne(x => x.Espacio).WithMany().HasForeignKey(x => x.IdEspacio);
        });
        mb.Entity<TipoEvaluacion>(e =>
        {
            e.ToTable("TipoEvaluacion"); e.HasKey(x => x.IdTipoEvaluacion);
            e.Property(x => x.Ponderacion).HasPrecision(5, 2);
        });
        mb.Entity<Calificacion>(e =>
        {
            e.ToTable("Calificacion"); e.HasKey(x => x.IdCalificacion);
            e.Property(x => x.Nota).HasPrecision(5, 2);
            e.Property(x => x.FechaRegistro).HasColumnType("datetime2(0)");
            e.HasOne(x => x.Inscripcion).WithMany().HasForeignKey(x => x.IdInscripcion);
            e.HasOne(x => x.AsignacionDocente).WithMany().HasForeignKey(x => x.IdAsignacionDocente);
            e.HasOne(x => x.Periodo).WithMany().HasForeignKey(x => x.IdPeriodo);
            e.HasOne(x => x.TipoEvaluacion).WithMany().HasForeignKey(x => x.IdTipoEvaluacion);
        });
        mb.Entity<Tarea>(e =>
        {
            e.ToTable("Tarea"); e.HasKey(x => x.IdTarea);
            e.Property(x => x.FechaPublicacion).HasColumnType("datetime2(0)");
            e.Property(x => x.FechaEntrega).HasColumnType("datetime2(0)");
            e.HasOne(x => x.AsignacionDocente).WithMany().HasForeignKey(x => x.IdAsignacionDocente);
        });
        mb.Entity<EntregaTarea>(e =>
        {
            e.ToTable("EntregaTarea"); e.HasKey(x => x.IdEntrega);
            e.Property(x => x.FechaEntrega).HasColumnType("datetime2(0)");
            e.HasOne(x => x.Tarea).WithMany().HasForeignKey(x => x.IdTarea);
            e.HasOne(x => x.Inscripcion).WithMany().HasForeignKey(x => x.IdInscripcion);
            e.HasOne(x => x.Calificacion).WithOne().HasForeignKey<EntregaTarea>(x => x.IdCalificacion);
        });
        mb.Entity<SesionClase>(e =>
        {
            e.ToTable("SesionClase"); e.HasKey(x => x.IdSesionClase);
            e.Property(x => x.Fecha).HasColumnType("date");
            e.Property(x => x.HoraRegistro).HasColumnType("datetime2(0)");
            e.HasOne(x => x.Bloque).WithMany().HasForeignKey(x => x.IdBloque);
            e.HasOne(x => x.UsuarioRegistro).WithMany().HasForeignKey(x => x.IdUsuarioRegistro);
        });
        mb.Entity<AsistenciaEstudiante>(e =>
        {
            e.ToTable("AsistenciaEstudiante"); e.HasKey(x => x.IdAsistencia);
            e.Property(x => x.HoraLlegada).HasColumnType("time(0)");
            e.HasOne(x => x.SesionClase).WithMany().HasForeignKey(x => x.IdSesionClase);
            e.HasOne(x => x.Inscripcion).WithMany().HasForeignKey(x => x.IdInscripcion);
        });
        mb.Entity<Justificacion>(e =>
        {
            e.ToTable("Justificacion"); e.HasKey(x => x.IdJustificacion);
            e.Property(x => x.FechaPresentacion).HasColumnType("date");
            e.Property(x => x.FechaRegistro).HasColumnType("datetime2(0)");
            e.HasOne(x => x.Asistencia).WithOne().HasForeignKey<Justificacion>(x => x.IdAsistencia);
        });
        mb.Entity<ArchivoAdjunto>(e =>
        {
            e.ToTable("ArchivoAdjunto"); e.HasKey(x => x.IdArchivo);
            e.Property(x => x.FechaSubida).HasColumnType("datetime2(0)");
            e.HasOne(x => x.Tarea).WithMany().HasForeignKey(x => x.IdTarea);
            e.HasOne(x => x.Justificacion).WithMany().HasForeignKey(x => x.IdJustificacion);
        });
        mb.Entity<SolicitudAutorizacion>(e =>
        {
            e.ToTable("SolicitudAutorizacion"); e.HasKey(x => x.IdSolicitud);
            e.Property(x => x.Estado).IsConcurrencyToken();
            e.Property(x => x.FechaSolicitud).HasColumnType("datetime2(0)");
            e.Property(x => x.FechaRespuesta).HasColumnType("datetime2(0)");
            e.HasOne(x => x.UsuarioSolicitante).WithMany().HasForeignKey(x => x.IdUsuarioSolicitante);
            e.HasOne(x => x.UsuarioAprobador).WithMany().HasForeignKey(x => x.IdUsuarioAprobador);
            e.HasOne(x => x.Calificacion).WithMany().HasForeignKey(x => x.IdCalificacion);
            e.HasOne(x => x.Justificacion).WithMany().HasForeignKey(x => x.IdJustificacion);
            // La columna idSesionClase se mapea como escalar; no se navega desde la solicitud.
        });
        mb.Entity<ParametroAsistencia>(e => { e.ToTable("ParametroAsistencia"); e.HasKey(x => x.IdParametro); });

        // ---- Vistas ----
        mb.Entity<Boleta>(e =>
        {
            e.ToTable("Boleta");
            e.HasKey(x => x.IdBoleta);
            e.Property(x => x.PromedioGeneral).HasPrecision(5, 2);
            e.HasMany(x => x.Detalles).WithOne().HasForeignKey(x => x.IdBoleta);
        });
        mb.Entity<DetalleBoleta>(e =>
        {
            e.ToTable("DetalleBoleta");
            e.HasKey(x => x.IdDetalleBoleta);
            e.Property(x => x.NotaFinal).HasPrecision(5, 2);
        });
        mb.Entity<PromedioMateriaPeriodo>(e =>
        {
            e.HasNoKey(); e.ToView("vw_PromedioMateriaPeriodo");
            e.Property(x => x.Promedio).HasPrecision(5, 2);
        });
        mb.Entity<AsistenciaMensual>(e => { e.HasNoKey(); e.ToView("vw_AsistenciaMensual"); });

        UsarNombresDeColumnaCamelCase(mb);
    }

    /// <summary>
    /// El script nombra las columnas en camelCase (idCalificacion, fechaRegistro...).
    /// Cada propiedad PascalCase se mapea a su columna con la primera letra en minúscula.
    /// </summary>
    private static void UsarNombresDeColumnaCamelCase(ModelBuilder mb)
    {
        foreach (var entidad in mb.Model.GetEntityTypes())
        {
            foreach (var propiedad in entidad.GetProperties())
            {
                var nombre = propiedad.Name;
                propiedad.SetColumnName(char.ToLowerInvariant(nombre[0]) + nombre[1..]);
            }
        }
    }
}
