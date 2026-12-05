using System;
using System.Collections.Generic;
using Estrella.Infrastructure.Datos.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

public partial class GestionEscolarContext : DbContext
{
    public GestionEscolarContext(DbContextOptions<GestionEscolarContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AreaAcademica> AreaAcademica { get; set; }

    public virtual DbSet<Auditoria> Auditoria { get; set; }

    public virtual DbSet<Curso> Curso { get; set; }

    public virtual DbSet<DetalleDevolucion> DetalleDevolucion { get; set; }

    public virtual DbSet<DetallePrestamo> DetallePrestamo { get; set; }

    public virtual DbSet<Devolucion> Devolucion { get; set; }

    public virtual DbSet<Ejemplar> Ejemplar { get; set; }

    public virtual DbSet<Estudiante> Estudiante { get; set; }

    public virtual DbSet<GestionAcademica> GestionAcademica { get; set; }

    public virtual DbSet<Inscripcion> Inscripcion { get; set; }

    public virtual DbSet<Libro> Libro { get; set; }

    public virtual DbSet<Materia> Materia { get; set; }

    public virtual DbSet<MaterialDidactico> MaterialDidactico { get; set; }

    public virtual DbSet<Multa> Multa { get; set; }

    public virtual DbSet<Notificacion> Notificacion { get; set; }

    public virtual DbSet<Paralelo> Paralelo { get; set; }

    public virtual DbSet<Persona> Persona { get; set; }

    public virtual DbSet<Personal> Personal { get; set; }

    public virtual DbSet<Prestamo> Prestamo { get; set; }

    public virtual DbSet<Recurso> Recurso { get; set; }

    public virtual DbSet<Restriccion> Restriccion { get; set; }

    public virtual DbSet<Rol> Rol { get; set; }

    public virtual DbSet<Solicitud> Solicitud { get; set; }

    public virtual DbSet<Usuario> Usuario { get; set; }

    public virtual DbSet<VwHistorialPrestamos> VwHistorialPrestamos { get; set; }

    public virtual DbSet<VwRecursoDisponibilidad> VwRecursoDisponibilidad { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AreaAcademica>(entity =>
        {
            entity.HasKey(e => e.IdAreaAcademica).HasName("PK__AreaAcad__50B7849313AB2665");

            entity.HasIndex(e => e.Nombre, "UQ__AreaAcad__72AFBCC689DEEBAD").IsUnique();

            entity.Property(e => e.IdAreaAcademica).HasColumnName("idAreaAcademica");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(250)
                .HasColumnName("descripcion");
            entity.Property(e => e.Nombre)
                .HasMaxLength(80)
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<Auditoria>(entity =>
        {
            entity.HasKey(e => e.IdAuditoria).HasName("PK__Auditori__F1F307010F671F31");

            entity.Property(e => e.IdAuditoria).HasColumnName("idAuditoria");
            entity.Property(e => e.Accion)
                .HasMaxLength(20)
                .HasColumnName("accion");
            entity.Property(e => e.Campo)
                .HasMaxLength(50)
                .HasColumnName("campo");
            entity.Property(e => e.Entidad)
                .HasMaxLength(50)
                .HasColumnName("entidad");
            entity.Property(e => e.FechaHora)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fechaHora");
            entity.Property(e => e.IdRegistro).HasColumnName("idRegistro");
            entity.Property(e => e.IdUsuario).HasColumnName("idUsuario");
            entity.Property(e => e.Motivo)
                .HasMaxLength(400)
                .HasColumnName("motivo");
            entity.Property(e => e.ValorAnterior)
                .HasMaxLength(400)
                .HasColumnName("valorAnterior");
            entity.Property(e => e.ValorNuevo)
                .HasMaxLength(400)
                .HasColumnName("valorNuevo");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Auditoria)
                .HasForeignKey(d => d.IdUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Auditoria__idUsu__00200768");
        });

        modelBuilder.Entity<Curso>(entity =>
        {
            entity.HasKey(e => e.IdCurso).HasName("PK__Curso__8551ED059C8D3147");

            entity.HasIndex(e => new { e.Nivel, e.Grado }, "UQ_Curso_NivelGrado").IsUnique();

            entity.Property(e => e.IdCurso).HasColumnName("idCurso");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.Grado).HasColumnName("grado");
            entity.Property(e => e.Nivel)
                .HasMaxLength(20)
                .HasColumnName("nivel");
            entity.Property(e => e.Nombre)
                .HasMaxLength(60)
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<DetalleDevolucion>(entity =>
        {
            entity.HasKey(e => e.IdDetalleDevolucion).HasName("PK__DetalleD__1AE5574EBAD2A0C9");

            entity.HasIndex(e => e.IdDetallePrestamo, "UQ__DetalleD__5D283E2F170525F0").IsUnique();

            entity.Property(e => e.IdDetalleDevolucion).HasColumnName("idDetalleDevolucion");
            entity.Property(e => e.IdDetallePrestamo).HasColumnName("idDetallePrestamo");
            entity.Property(e => e.IdDevolucion).HasColumnName("idDevolucion");
            entity.Property(e => e.Observaciones)
                .HasMaxLength(300)
                .HasColumnName("observaciones");
            entity.Property(e => e.Resultado)
                .HasMaxLength(20)
                .HasColumnName("resultado");

            entity.HasOne(d => d.IdDetallePrestamoNavigation).WithOne(p => p.DetalleDevolucion)
                .HasForeignKey<DetalleDevolucion>(d => d.IdDetallePrestamo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DetalleDe__idDet__7908F585");

            entity.HasOne(d => d.IdDevolucionNavigation).WithMany(p => p.DetalleDevolucion)
                .HasForeignKey(d => d.IdDevolucion)
                .HasConstraintName("FK__DetalleDe__idDev__7814D14C");
        });

        modelBuilder.Entity<DetallePrestamo>(entity =>
        {
            entity.HasKey(e => e.IdDetallePrestamo).HasName("PK__DetalleP__5D283E2ED05F7F94");

            entity.HasIndex(e => new { e.IdPrestamo, e.IdEjemplar }, "UQ_DetallePrestamo").IsUnique();

            entity.Property(e => e.IdDetallePrestamo).HasColumnName("idDetallePrestamo");
            entity.Property(e => e.IdEjemplar).HasColumnName("idEjemplar");
            entity.Property(e => e.IdPrestamo).HasColumnName("idPrestamo");

            entity.HasOne(d => d.IdEjemplarNavigation).WithMany(p => p.DetallePrestamo)
                .HasForeignKey(d => d.IdEjemplar)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DetallePr__idEje__6F7F8B4B");

            entity.HasOne(d => d.IdPrestamoNavigation).WithMany(p => p.DetallePrestamo)
                .HasForeignKey(d => d.IdPrestamo)
                .HasConstraintName("FK__DetallePr__idPre__6E8B6712");
        });

        modelBuilder.Entity<Devolucion>(entity =>
        {
            entity.HasKey(e => e.IdDevolucion).HasName("PK__Devoluci__BFAF069A21C64924");

            entity.Property(e => e.IdDevolucion).HasColumnName("idDevolucion");
            entity.Property(e => e.FechaDevolucion)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fechaDevolucion");
            entity.Property(e => e.IdPersonalRecibe).HasColumnName("idPersonalRecibe");
            entity.Property(e => e.IdPrestamo).HasColumnName("idPrestamo");
            entity.Property(e => e.Observaciones)
                .HasMaxLength(400)
                .HasColumnName("observaciones");

            entity.HasOne(d => d.IdPersonalRecibeNavigation).WithMany(p => p.Devolucion)
                .HasForeignKey(d => d.IdPersonalRecibe)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Devolucio__idPer__73501C2F");

            entity.HasOne(d => d.IdPrestamoNavigation).WithMany(p => p.Devolucion)
                .HasForeignKey(d => d.IdPrestamo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Devolucio__idPre__725BF7F6");
        });

        modelBuilder.Entity<Ejemplar>(entity =>
        {
            entity.HasKey(e => e.IdEjemplar).HasName("PK__Ejemplar__164B53DCF840E68A");

            entity.HasIndex(e => e.CodigoInventario, "UQ__Ejemplar__8B51374131AB1CE9").IsUnique();

            entity.Property(e => e.IdEjemplar).HasColumnName("idEjemplar");
            entity.Property(e => e.CodigoInventario)
                .HasMaxLength(30)
                .HasColumnName("codigoInventario");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Disponible")
                .HasColumnName("estado");
            entity.Property(e => e.IdRecurso).HasColumnName("idRecurso");

            entity.HasOne(d => d.IdRecursoNavigation).WithMany(p => p.Ejemplar)
                .HasForeignKey(d => d.IdRecurso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Ejemplar__idRecu__53D770D6");
        });

        modelBuilder.Entity<Estudiante>(entity =>
        {
            entity.HasKey(e => e.IdPersona).HasName("PK__Estudian__A47881418F6025B5");

            entity.HasIndex(e => e.CodigoRude, "UQ__Estudian__5509DB21BB082F4D").IsUnique();

            entity.Property(e => e.IdPersona)
                .ValueGeneratedNever()
                .HasColumnName("idPersona");
            entity.Property(e => e.CodigoRude)
                .HasMaxLength(20)
                .HasColumnName("codigoRude");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Activo")
                .HasColumnName("estado");
            entity.Property(e => e.FechaIngreso).HasColumnName("fechaIngreso");

            entity.HasOne(d => d.IdPersonaNavigation).WithOne(p => p.Estudiante)
                .HasForeignKey<Estudiante>(d => d.IdPersona)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Estudiant__idPer__68487DD7");
        });

        modelBuilder.Entity<GestionAcademica>(entity =>
        {
            entity.HasKey(e => e.IdGestion).HasName("PK__GestionA__972EA26FA39C2379");

            entity.HasIndex(e => e.Anio, "UQ__GestionA__61B22F46AB17E3BC").IsUnique();

            entity.Property(e => e.IdGestion).HasColumnName("idGestion");
            entity.Property(e => e.Anio).HasColumnName("anio");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Planificada")
                .HasColumnName("estado");
            entity.Property(e => e.FechaFin).HasColumnName("fechaFin");
            entity.Property(e => e.FechaInicio).HasColumnName("fechaInicio");
            entity.Property(e => e.FechaInicioClases).HasColumnName("fechaInicioClases");
        });

        modelBuilder.Entity<Inscripcion>(entity =>
        {
            entity.HasKey(e => e.IdInscripcion).HasName("PK__Inscripc__3D58AB6908E30088");

            entity.HasIndex(e => new { e.IdEstudiante, e.IdGestion }, "UX_Inscripcion_Vigente")
                .IsUnique()
                .HasFilter("([estado] IN (N'Pendiente', N'Activa'))");

            entity.Property(e => e.IdInscripcion).HasColumnName("idInscripcion");
            entity.Property(e => e.DocumentacionCompleta).HasColumnName("documentacionCompleta");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Pendiente")
                .HasColumnName("estado");
            entity.Property(e => e.FechaAnulacion)
                .HasPrecision(0)
                .HasColumnName("fechaAnulacion");
            entity.Property(e => e.FechaInscripcion)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fechaInscripcion");
            entity.Property(e => e.IdEstudiante).HasColumnName("idEstudiante");
            entity.Property(e => e.IdGestion).HasColumnName("idGestion");
            entity.Property(e => e.IdParalelo).HasColumnName("idParalelo");
            entity.Property(e => e.IdUsuarioRegistro).HasColumnName("idUsuarioRegistro");
            entity.Property(e => e.MotivoAnulacion)
                .HasMaxLength(300)
                .HasColumnName("motivoAnulacion");
            entity.Property(e => e.PagoInicial)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("pagoInicial");

            entity.HasOne(d => d.IdEstudianteNavigation).WithMany(p => p.Inscripcion)
                .HasForeignKey(d => d.IdEstudiante)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Inscripci__idEst__32AB8735");

            entity.HasOne(d => d.IdGestionNavigation).WithMany(p => p.Inscripcion)
                .HasForeignKey(d => d.IdGestion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Inscripci__idGes__3493CFA7");

            entity.HasOne(d => d.IdParaleloNavigation).WithMany(p => p.Inscripcion)
                .HasForeignKey(d => d.IdParalelo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Inscripci__idPar__339FAB6E");

            entity.HasOne(d => d.IdUsuarioRegistroNavigation).WithMany(p => p.Inscripcion)
                .HasForeignKey(d => d.IdUsuarioRegistro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Inscripci__idUsu__3587F3E0");
        });

        modelBuilder.Entity<Libro>(entity =>
        {
            entity.HasKey(e => e.IdRecurso).HasName("PK__Libro__14E4BF4E8EBF73C0");

            entity.Property(e => e.IdRecurso)
                .ValueGeneratedNever()
                .HasColumnName("idRecurso");
            entity.Property(e => e.AnioPublicacion).HasColumnName("anioPublicacion");
            entity.Property(e => e.Autor)
                .HasMaxLength(150)
                .HasColumnName("autor");
            entity.Property(e => e.Editorial)
                .HasMaxLength(100)
                .HasColumnName("editorial");
            entity.Property(e => e.Isbn)
                .HasMaxLength(20)
                .HasColumnName("isbn");

            entity.HasOne(d => d.IdRecursoNavigation).WithOne(p => p.Libro)
                .HasForeignKey<Libro>(d => d.IdRecurso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Libro__idRecurso__4B422AD5");
        });

        modelBuilder.Entity<Materia>(entity =>
        {
            entity.HasKey(e => e.IdMateria).HasName("PK__Materia__4B740AB3DEF6358A");

            entity.HasIndex(e => e.Codigo, "UQ__Materia__40F9A206CE9AAF61").IsUnique();

            entity.Property(e => e.IdMateria).HasColumnName("idMateria");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.CargaHorariaSemanal).HasColumnName("cargaHorariaSemanal");
            entity.Property(e => e.Codigo)
                .HasMaxLength(15)
                .HasColumnName("codigo");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(250)
                .HasColumnName("descripcion");
            entity.Property(e => e.IdAreaAcademica).HasColumnName("idAreaAcademica");
            entity.Property(e => e.Nombre)
                .HasMaxLength(80)
                .HasColumnName("nombre");

            entity.HasOne(d => d.IdAreaAcademicaNavigation).WithMany(p => p.Materia)
                .HasForeignKey(d => d.IdAreaAcademica)
                .HasConstraintName("FK__Materia__idAreaA__1F98B2C1");
        });

        modelBuilder.Entity<MaterialDidactico>(entity =>
        {
            entity.HasKey(e => e.IdRecurso).HasName("PK__Material__14E4BF4E4217C147");

            entity.Property(e => e.IdRecurso)
                .ValueGeneratedNever()
                .HasColumnName("idRecurso");
            entity.Property(e => e.Formato)
                .HasMaxLength(50)
                .HasColumnName("formato");
            entity.Property(e => e.IdMateria).HasColumnName("idMateria");
            entity.Property(e => e.Nivel)
                .HasMaxLength(20)
                .HasColumnName("nivel");

            entity.HasOne(d => d.IdMateriaNavigation).WithMany(p => p.MaterialDidactico)
                .HasForeignKey(d => d.IdMateria)
                .HasConstraintName("FK__MaterialD__idMat__4F12BBB9");

            entity.HasOne(d => d.IdRecursoNavigation).WithOne(p => p.MaterialDidactico)
                .HasForeignKey<MaterialDidactico>(d => d.IdRecurso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MaterialD__idRec__4E1E9780");
        });

        modelBuilder.Entity<Multa>(entity =>
        {
            entity.HasKey(e => e.IdMulta).HasName("PK__Multa__0B16932D69A960CA");

            entity.HasIndex(e => e.Nombre, "UQ__Multa__72AFBCC6549213B5").IsUnique();

            entity.Property(e => e.IdMulta).HasColumnName("idMulta");
            entity.Property(e => e.Activa)
                .HasDefaultValue(true)
                .HasColumnName("activa");
            entity.Property(e => e.Causa)
                .HasMaxLength(20)
                .HasColumnName("causa");
            entity.Property(e => e.DuracionDias).HasColumnName("duracionDias");
            entity.Property(e => e.Nombre)
                .HasMaxLength(100)
                .HasColumnName("nombre");
            entity.Property(e => e.TipoRestriccion)
                .HasMaxLength(30)
                .HasColumnName("tipoRestriccion");
            entity.Property(e => e.VigenteDesde)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("vigenteDesde");
        });

        modelBuilder.Entity<Notificacion>(entity =>
        {
            entity.HasKey(e => e.IdNotificacion).HasName("PK__Notifica__AFE1D7E49A182E15");

            entity.Property(e => e.IdNotificacion).HasColumnName("idNotificacion");
            entity.Property(e => e.Asunto)
                .HasMaxLength(150)
                .HasColumnName("asunto");
            entity.Property(e => e.Canal)
                .HasMaxLength(20)
                .HasColumnName("canal");
            entity.Property(e => e.EntidadReferencia)
                .HasMaxLength(50)
                .HasColumnName("entidadReferencia");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Pendiente")
                .HasColumnName("estado");
            entity.Property(e => e.FechaCreacion)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fechaCreacion");
            entity.Property(e => e.FechaEnvio)
                .HasPrecision(0)
                .HasColumnName("fechaEnvio");
            entity.Property(e => e.IdPersonaDestino).HasColumnName("idPersonaDestino");
            entity.Property(e => e.IdReferencia).HasColumnName("idReferencia");
            entity.Property(e => e.Intentos).HasColumnName("intentos");
            entity.Property(e => e.Mensaje)
                .HasMaxLength(1000)
                .HasColumnName("mensaje");
            entity.Property(e => e.Tipo)
                .HasMaxLength(50)
                .HasColumnName("tipo");

            entity.HasOne(d => d.IdPersonaDestinoNavigation).WithMany(p => p.Notificacion)
                .HasForeignKey(d => d.IdPersonaDestino)
                .HasConstraintName("FK__Notificac__idPer__787EE5A0");
        });

        modelBuilder.Entity<Paralelo>(entity =>
        {
            entity.HasKey(e => e.IdParalelo).HasName("PK__Paralelo__BC6AD3ACAB533D3B");

            entity.HasIndex(e => new { e.IdCurso, e.IdTurno, e.Letra }, "UQ_Paralelo").IsUnique();

            entity.Property(e => e.IdParalelo).HasColumnName("idParalelo");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.CupoMaximo).HasColumnName("cupoMaximo");
            entity.Property(e => e.IdCurso).HasColumnName("idCurso");
            entity.Property(e => e.IdTurno).HasColumnName("idTurno");
            entity.Property(e => e.Letra)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("letra");

            entity.HasOne(d => d.IdCursoNavigation).WithMany(p => p.Paralelo)
                .HasForeignKey(d => d.IdCurso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Paralelo__idCurs__18EBB532");
        });

        modelBuilder.Entity<Persona>(entity =>
        {
            entity.HasKey(e => e.IdPersona).HasName("PK__Persona__A4788141587ADA80");

            entity.HasIndex(e => e.Ci, "UQ__Persona__32136662AA67F2C9").IsUnique();

            entity.Property(e => e.IdPersona).HasColumnName("idPersona");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.Apellidos)
                .HasMaxLength(80)
                .HasColumnName("apellidos");
            entity.Property(e => e.Ci)
                .HasMaxLength(20)
                .HasColumnName("ci");
            entity.Property(e => e.Correo)
                .HasMaxLength(120)
                .HasColumnName("correo");
            entity.Property(e => e.Direccion)
                .HasMaxLength(200)
                .HasColumnName("direccion");
            entity.Property(e => e.FechaNacimiento).HasColumnName("fechaNacimiento");
            entity.Property(e => e.FechaRegistro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fechaRegistro");
            entity.Property(e => e.Nombres)
                .HasMaxLength(80)
                .HasColumnName("nombres");
            entity.Property(e => e.Sexo)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("sexo");
            entity.Property(e => e.Telefono)
                .HasMaxLength(20)
                .HasColumnName("telefono");
        });

        modelBuilder.Entity<Personal>(entity =>
        {
            entity.HasKey(e => e.IdPersona).HasName("PK__Personal__A47881412C0E1DB2");

            entity.HasIndex(e => e.CodigoEmpleado, "UQ__Personal__18674A5AFCB3EDE8").IsUnique();

            entity.Property(e => e.IdPersona)
                .ValueGeneratedNever()
                .HasColumnName("idPersona");
            entity.Property(e => e.CodigoEmpleado)
                .HasMaxLength(20)
                .HasColumnName("codigoEmpleado");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Activo")
                .HasColumnName("estado");
            entity.Property(e => e.TipoPersonal)
                .HasMaxLength(20)
                .HasColumnName("tipoPersonal");

            entity.HasOne(d => d.IdPersonaNavigation).WithOne(p => p.Personal)
                .HasForeignKey<Personal>(d => d.IdPersona)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Personal__idPers__5AEE82B9");
        });

        modelBuilder.Entity<Prestamo>(entity =>
        {
            entity.HasKey(e => e.IdPrestamo).HasName("PK__Prestamo__A4876C13945E4286");

            entity.HasIndex(e => e.IdSolicitud, "UX_Prestamo_Solicitud")
                .IsUnique()
                .HasFilter("([idSolicitud] IS NOT NULL)");

            entity.Property(e => e.IdPrestamo).HasColumnName("idPrestamo");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Prestado")
                .HasColumnName("estado");
            entity.Property(e => e.FechaCierre)
                .HasPrecision(0)
                .HasColumnName("fechaCierre");
            entity.Property(e => e.FechaDevolucionPrevista)
                .HasPrecision(0)
                .HasColumnName("fechaDevolucionPrevista");
            entity.Property(e => e.FechaPrestamo)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fechaPrestamo");
            entity.Property(e => e.IdPersonaPrestatario).HasColumnName("idPersonaPrestatario");
            entity.Property(e => e.IdPersonalEntrega).HasColumnName("idPersonalEntrega");
            entity.Property(e => e.IdSolicitud).HasColumnName("idSolicitud");
            entity.Property(e => e.Observaciones)
                .HasMaxLength(400)
                .HasColumnName("observaciones");

            entity.HasOne(d => d.IdPersonaPrestatarioNavigation).WithMany(p => p.Prestamo)
                .HasForeignKey(d => d.IdPersonaPrestatario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Prestamo__idPers__65F62111");

            entity.HasOne(d => d.IdPersonalEntregaNavigation).WithMany(p => p.Prestamo)
                .HasForeignKey(d => d.IdPersonalEntrega)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Prestamo__idPers__66EA454A");

            entity.HasOne(d => d.IdSolicitudNavigation).WithOne(p => p.Prestamo)
                .HasForeignKey<Prestamo>(d => d.IdSolicitud)
                .HasConstraintName("FK__Prestamo__idSoli__6501FCD8");
        });

        modelBuilder.Entity<Recurso>(entity =>
        {
            entity.HasKey(e => e.IdRecurso).HasName("PK__Recurso__14E4BF4ED42C83B9");

            entity.HasIndex(e => e.Codigo, "UQ__Recurso__40F9A206131B25CF").IsUnique();

            entity.Property(e => e.IdRecurso).HasColumnName("idRecurso");
            entity.Property(e => e.Codigo)
                .HasMaxLength(20)
                .HasColumnName("codigo");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(400)
                .HasColumnName("descripcion");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Disponible")
                .HasColumnName("estado");
            entity.Property(e => e.FechaRegistro)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("fechaRegistro");
            entity.Property(e => e.Nombre)
                .HasMaxLength(150)
                .HasColumnName("nombre");
            entity.Property(e => e.Tipo)
                .HasMaxLength(20)
                .HasColumnName("tipo");
            entity.Property(e => e.Ubicacion)
                .HasMaxLength(100)
                .HasColumnName("ubicacion");
        });

        modelBuilder.Entity<Restriccion>(entity =>
        {
            entity.HasKey(e => e.IdRestriccion).HasName("PK__Restricc__E77BDD42CDF7DCD9");

            entity.Property(e => e.IdRestriccion).HasColumnName("idRestriccion");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Vigente")
                .HasColumnName("estado");
            entity.Property(e => e.FechaFin)
                .HasPrecision(0)
                .HasColumnName("fechaFin");
            entity.Property(e => e.FechaInicio)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fechaInicio");
            entity.Property(e => e.IdDetalleDevolucion).HasColumnName("idDetalleDevolucion");
            entity.Property(e => e.IdMulta).HasColumnName("idMulta");
            entity.Property(e => e.IdPersona).HasColumnName("idPersona");
            entity.Property(e => e.MotivoAplicado)
                .HasMaxLength(300)
                .HasColumnName("motivoAplicado");
            entity.Property(e => e.TipoRestriccion)
                .HasMaxLength(30)
                .HasColumnName("tipoRestriccion");

            entity.HasOne(d => d.IdDetalleDevolucionNavigation).WithMany(p => p.Restriccion)
                .HasForeignKey(d => d.IdDetalleDevolucion)
                .HasConstraintName("FK__Restricci__idDet__0662F0A3");

            entity.HasOne(d => d.IdMultaNavigation).WithMany(p => p.Restriccion)
                .HasForeignKey(d => d.IdMulta)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Restricci__idMul__056ECC6A");

            entity.HasOne(d => d.IdPersonaNavigation).WithMany(p => p.Restriccion)
                .HasForeignKey(d => d.IdPersona)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Restricci__idPer__047AA831");
        });

        modelBuilder.Entity<Rol>(entity =>
        {
            entity.HasKey(e => e.IdRol).HasName("PK__Rol__3C872F7640268321");

            entity.HasIndex(e => e.Nombre, "UQ__Rol__72AFBCC659E75553").IsUnique();

            entity.Property(e => e.IdRol).HasColumnName("idRol");
            entity.Property(e => e.Nombre)
                .HasMaxLength(50)
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<Solicitud>(entity =>
        {
            entity.HasKey(e => e.IdSolicitud).HasName("PK__Solicitu__D801DDB840EF07C3");

            entity.Property(e => e.IdSolicitud).HasColumnName("idSolicitud");
            entity.Property(e => e.CantidadAprobada).HasColumnName("cantidadAprobada");
            entity.Property(e => e.CantidadSolicitada).HasColumnName("cantidadSolicitada");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Pendiente")
                .HasColumnName("estado");
            entity.Property(e => e.FechaFinSolicitada)
                .HasPrecision(0)
                .HasColumnName("fechaFinSolicitada");
            entity.Property(e => e.FechaInicioUso)
                .HasPrecision(0)
                .HasColumnName("fechaInicioUso");
            entity.Property(e => e.FechaSolicitud)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fechaSolicitud");
            entity.Property(e => e.IdPersonaSolicitante).HasColumnName("idPersonaSolicitante");
            entity.Property(e => e.IdPersonalAtiende).HasColumnName("idPersonalAtiende");
            entity.Property(e => e.IdRecurso).HasColumnName("idRecurso");
            entity.Property(e => e.MotivoRechazo)
                .HasMaxLength(300)
                .HasColumnName("motivoRechazo");
            entity.Property(e => e.TipoPrestamo)
                .HasMaxLength(20)
                .HasColumnName("tipoPrestamo");

            entity.HasOne(d => d.IdPersonaSolicitanteNavigation).WithMany(p => p.Solicitud)
                .HasForeignKey(d => d.IdPersonaSolicitante)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Solicitud__idPer__589C25F3");

            entity.HasOne(d => d.IdPersonalAtiendeNavigation).WithMany(p => p.Solicitud)
                .HasForeignKey(d => d.IdPersonalAtiende)
                .HasConstraintName("FK__Solicitud__idPer__5A846E65");

            entity.HasOne(d => d.IdRecursoNavigation).WithMany(p => p.Solicitud)
                .HasForeignKey(d => d.IdRecurso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Solicitud__idRec__59904A2C");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario).HasName("PK__Usuario__645723A6A4D2C365");

            entity.HasIndex(e => e.NombreUsuario, "UQ__Usuario__A0436BD7CE5E2719").IsUnique();

            entity.HasIndex(e => e.IdPersona, "UX_Usuario_Persona")
                .IsUnique()
                .HasFilter("([idPersona] IS NOT NULL)");

            entity.Property(e => e.IdUsuario).HasColumnName("idUsuario");
            entity.Property(e => e.ContrasenaHash)
                .HasMaxLength(200)
                .HasColumnName("contrasenaHash");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("Activo")
                .HasColumnName("estado");
            entity.Property(e => e.IdPersona).HasColumnName("idPersona");
            entity.Property(e => e.IdRol).HasColumnName("idRol");
            entity.Property(e => e.NombreUsuario)
                .HasMaxLength(50)
                .HasColumnName("nombreUsuario");

            entity.HasOne(d => d.IdPersonaNavigation).WithOne(p => p.Usuario)
                .HasForeignKey<Usuario>(d => d.IdPersona)
                .HasConstraintName("FK__Usuario__idPerso__5441852A");

            entity.HasOne(d => d.IdRolNavigation).WithMany(p => p.Usuario)
                .HasForeignKey(d => d.IdRol)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Usuario__idRol__5535A963");
        });

        modelBuilder.Entity<VwHistorialPrestamos>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_HistorialPrestamos");

            entity.Property(e => e.Cantidad).HasColumnName("cantidad");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasColumnName("estado");
            entity.Property(e => e.FechaCierre)
                .HasPrecision(0)
                .HasColumnName("fechaCierre");
            entity.Property(e => e.FechaDevolucionPrevista)
                .HasPrecision(0)
                .HasColumnName("fechaDevolucionPrevista");
            entity.Property(e => e.FechaPrestamo)
                .HasPrecision(0)
                .HasColumnName("fechaPrestamo");
            entity.Property(e => e.IdPersona).HasColumnName("idPersona");
            entity.Property(e => e.IdPrestamo).HasColumnName("idPrestamo");
            entity.Property(e => e.IdRecurso).HasColumnName("idRecurso");
            entity.Property(e => e.Prestatario)
                .HasMaxLength(161)
                .HasColumnName("prestatario");
            entity.Property(e => e.Recurso)
                .HasMaxLength(150)
                .HasColumnName("recurso");
        });

        modelBuilder.Entity<VwRecursoDisponibilidad>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_RecursoDisponibilidad");

            entity.Property(e => e.CantidadDisponible).HasColumnName("cantidadDisponible");
            entity.Property(e => e.CantidadTotal).HasColumnName("cantidadTotal");
            entity.Property(e => e.Codigo)
                .HasMaxLength(20)
                .HasColumnName("codigo");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasColumnName("estado");
            entity.Property(e => e.IdRecurso).HasColumnName("idRecurso");
            entity.Property(e => e.Nombre)
                .HasMaxLength(150)
                .HasColumnName("nombre");
            entity.Property(e => e.Tipo)
                .HasMaxLength(20)
                .HasColumnName("tipo");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
