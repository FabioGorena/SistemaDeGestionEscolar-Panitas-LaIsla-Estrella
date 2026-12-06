/* ==========================================================================
   SISTEMA DE GESTIÓN ESCOLAR — Base de datos SQL Server
   Alcance: SOLO los módulos de los equipos
     · PANITAS : Módulo 1 Cursos y materias (CU01–CU04)
                 Módulo 2 Inscripciones     (CU05–CU09)
     · LA ISLA : Calificaciones, tareas y asistencia (UC1–UC12)
     · ESTRELLA: Libros y recursos didácticos (CU01–CU07)
   Las tablas marcadas como [SIMULADO] pertenecen a otros módulos
   (Seguridad, Personal, Espacios, Conducta) y solo tienen lo mínimo
   para que las FK funcionen; sus datos son de prueba.
   Ejecutar completo en SSMS / Azure Data Studio (usa GO).
   ========================================================================== */

USE master;
GO
IF DB_ID(N'GestionEscolar3Grupos') IS NOT NULL
BEGIN
    ALTER DATABASE GestionEscolar3Grupos SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE GestionEscolar3Grupos;
END
GO
CREATE DATABASE GestionEscolar3Grupos;
GO
USE GestionEscolar3Grupos;
GO

/* ==========================================================================
   1. PERSONAS (compartido Panitas + La Isla) y tablas SIMULADAS
   ========================================================================== */

-- [SIMULADO] Módulo Seguridad
CREATE TABLE Rol (
    idRol        INT IDENTITY(1,1) PRIMARY KEY,
    nombre       NVARCHAR(50)  NOT NULL UNIQUE
);

CREATE TABLE Persona (
    idPersona        INT IDENTITY(1,1) PRIMARY KEY,
    ci               NVARCHAR(20)  NOT NULL UNIQUE,
    nombres          NVARCHAR(80)  NOT NULL,
    apellidos        NVARCHAR(80)  NOT NULL,
    fechaNacimiento  DATE          NULL,
    sexo             CHAR(1)       NULL CHECK (sexo IN (N'M', N'F')),
    telefono         NVARCHAR(20)  NULL,
    correo           NVARCHAR(120) NULL,
    direccion        NVARCHAR(200) NULL,
    fechaRegistro    DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    activo           BIT           NOT NULL DEFAULT 1
);

-- [SIMULADO] Módulo Seguridad
CREATE TABLE Usuario (
    idUsuario       INT IDENTITY(1,1) PRIMARY KEY,
    idPersona       INT           NULL REFERENCES Persona(idPersona),
    idRol           INT           NOT NULL REFERENCES Rol(idRol),
    nombreUsuario   NVARCHAR(50)  NOT NULL UNIQUE,
    contrasenaHash  NVARCHAR(200) NOT NULL,
    estado          NVARCHAR(20)  NOT NULL DEFAULT N'Activo' CHECK (estado IN (N'Activo', N'Inactivo', N'Bloqueado'))
);
CREATE UNIQUE INDEX UX_Usuario_Persona ON Usuario(idPersona) WHERE idPersona IS NOT NULL;

-- [SIMULADO] Módulo Personal
CREATE TABLE Personal (
    idPersona       INT PRIMARY KEY REFERENCES Persona(idPersona),
    codigoEmpleado  NVARCHAR(20)  NOT NULL UNIQUE,
    tipoPersonal    NVARCHAR(20)  NOT NULL CHECK (tipoPersonal IN (N'Directivo', N'Docente', N'Administrativo', N'Apoyo')),
    estado          NVARCHAR(20)  NOT NULL DEFAULT N'Activo' CHECK (estado IN (N'Activo', N'Licencia', N'Inactivo'))
);

-- [SIMULADO] Módulo Personal
CREATE TABLE Docente (
    idPersona     INT PRIMARY KEY REFERENCES Personal(idPersona),
    especialidad  NVARCHAR(100) NULL
);

-- [SIMULADO] Módulo Espacios / Estructura física
CREATE TABLE Espacio (
    idEspacio  INT IDENTITY(1,1) PRIMARY KEY,
    nombre     NVARCHAR(60) NOT NULL UNIQUE,
    capacidad  INT          NULL CHECK (capacidad > 0)
);

CREATE TABLE Estudiante (
    idPersona     INT PRIMARY KEY REFERENCES Persona(idPersona),
    codigoRude    NVARCHAR(20) NOT NULL UNIQUE,
    fechaIngreso  DATE         NOT NULL,
    estado        NVARCHAR(20) NOT NULL DEFAULT N'Activo' CHECK (estado IN (N'Activo', N'Retirado', N'Trasladado', N'Egresado'))
);

CREATE TABLE Tutor (
    idPersona            INT PRIMARY KEY REFERENCES Persona(idPersona),
    ocupacion            NVARCHAR(80) NULL,
    telefonoAlternativo  NVARCHAR(20) NULL
);

CREATE TABLE EstudianteTutor (
    idEstudiante         INT NOT NULL REFERENCES Estudiante(idPersona),
    idTutor              INT NOT NULL REFERENCES Tutor(idPersona),
    parentesco           NVARCHAR(30) NOT NULL,
    esTutorLegal         BIT NOT NULL DEFAULT 0,
    esContactoPrincipal  BIT NOT NULL DEFAULT 0,
    CONSTRAINT PK_EstudianteTutor PRIMARY KEY (idEstudiante, idTutor)
);

-- [SIMULADO] Módulo Conducta (lo usa Panitas CU08: al retirar se elimina el comportamiento)
CREATE TABLE Comportamiento (
    idComportamiento  INT IDENTITY(1,1) PRIMARY KEY,
    idEstudiante      INT NOT NULL REFERENCES Estudiante(idPersona),
    fecha             DATETIME2(0)  NOT NULL,
    descripcion       NVARCHAR(400) NOT NULL
);

/* ==========================================================================
   2. TRANSVERSALES (Notificación y Auditoría)
   ========================================================================== */
CREATE TABLE Notificacion (
    idNotificacion     INT IDENTITY(1,1) PRIMARY KEY,
    idPersonaDestino   INT NULL REFERENCES Persona(idPersona),
    tipo               NVARCHAR(50)  NOT NULL,
    asunto             NVARCHAR(150) NOT NULL,
    mensaje            NVARCHAR(1000) NOT NULL,
    canal              NVARCHAR(20)  NOT NULL CHECK (canal IN (N'Sistema', N'Correo', N'WhatsApp', N'SMS')),
    fechaCreacion      DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    fechaEnvio         DATETIME2(0)  NULL,
    estado             NVARCHAR(20)  NOT NULL DEFAULT N'Pendiente' CHECK (estado IN (N'Pendiente', N'Enviada', N'Fallida', N'Leida')),
    intentos           INT           NOT NULL DEFAULT 0,
    entidadReferencia  NVARCHAR(50)  NULL,
    idReferencia       INT           NULL
);

CREATE TABLE Auditoria (
    idAuditoria    BIGINT IDENTITY(1,1) PRIMARY KEY,
    idUsuario      INT NOT NULL REFERENCES Usuario(idUsuario),
    fechaHora      DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    accion         NVARCHAR(20)  NOT NULL CHECK (accion IN (N'Crear', N'Modificar', N'Eliminar', N'CambiarEstado', N'Anular')),
    entidad        NVARCHAR(50)  NOT NULL,
    idRegistro     INT           NOT NULL,
    campo          NVARCHAR(50)  NULL,
    valorAnterior  NVARCHAR(400) NULL,
    valorNuevo     NVARCHAR(400) NULL,
    motivo         NVARCHAR(400) NULL
);

/* ==========================================================================
   3. PANITAS · Módulo 1: Cursos y materias (CU01–CU04)
   ========================================================================== */
CREATE TABLE Turno (
    idTurno     INT IDENTITY(1,1) PRIMARY KEY,
    nombre      NVARCHAR(10) NOT NULL UNIQUE CHECK (nombre IN (N'Manana', N'Tarde', N'Noche')),
    horaInicio  TIME(0) NOT NULL,
    horaFin     TIME(0) NOT NULL,
    CONSTRAINT CK_Turno_Horas CHECK (horaFin > horaInicio)
);

CREATE TABLE AreaAcademica (
    idAreaAcademica  INT IDENTITY(1,1) PRIMARY KEY,
    nombre           NVARCHAR(80)  NOT NULL UNIQUE,
    descripcion      NVARCHAR(250) NULL
);

CREATE TABLE GestionAcademica (
    idGestion          INT IDENTITY(1,1) PRIMARY KEY,
    anio               INT  NOT NULL UNIQUE,
    fechaInicio        DATE NOT NULL,
    fechaInicioClases  DATE NOT NULL,
    fechaFin           DATE NOT NULL,
    estado             NVARCHAR(20) NOT NULL DEFAULT N'Planificada' CHECK (estado IN (N'Planificada', N'EnCurso', N'Cerrada')),
    CONSTRAINT CK_Gestion_Fechas CHECK (fechaInicio <= fechaInicioClases AND fechaInicioClases < fechaFin)
);

CREATE TABLE Curso (
    idCurso  INT IDENTITY(1,1) PRIMARY KEY,
    nivel    NVARCHAR(20) NOT NULL CHECK (nivel IN (N'Inicial', N'Primaria', N'Secundaria')),
    grado    INT          NOT NULL CHECK (grado BETWEEN 1 AND 6),
    nombre   NVARCHAR(60) NOT NULL,
    activo   BIT          NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Curso_NivelGrado UNIQUE (nivel, grado)
);

CREATE TABLE Paralelo (
    idParalelo  INT IDENTITY(1,1) PRIMARY KEY,
    idCurso     INT NOT NULL REFERENCES Curso(idCurso),
    idTurno     INT NOT NULL REFERENCES Turno(idTurno),
    letra       NCHAR(1) NOT NULL,
    cupoMaximo  INT      NOT NULL CHECK (cupoMaximo > 0),
    activo      BIT      NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Paralelo UNIQUE (idCurso, idTurno, letra)
);

CREATE TABLE Materia (
    idMateria            INT IDENTITY(1,1) PRIMARY KEY,
    idAreaAcademica      INT NULL REFERENCES AreaAcademica(idAreaAcademica),
    codigo               NVARCHAR(15)  NOT NULL UNIQUE,
    nombre               NVARCHAR(80)  NOT NULL,
    descripcion          NVARCHAR(250) NULL,
    cargaHorariaSemanal  INT NOT NULL CHECK (cargaHorariaSemanal > 0),
    activo               BIT NOT NULL DEFAULT 1
);

CREATE TABLE MallaCurricular (
    idMalla     INT IDENTITY(1,1) PRIMARY KEY,
    idGestion   INT NOT NULL REFERENCES GestionAcademica(idGestion),
    idParalelo  INT NOT NULL REFERENCES Paralelo(idParalelo),
    estado      NVARCHAR(20) NOT NULL DEFAULT N'Borrador' CHECK (estado IN (N'Borrador', N'Vigente', N'Cerrada')),
    CONSTRAINT UQ_Malla UNIQUE (idGestion, idParalelo)
);

CREATE TABLE DetalleMalla (
    idDetalleMalla   INT IDENTITY(1,1) PRIMARY KEY,
    idMalla          INT NOT NULL REFERENCES MallaCurricular(idMalla) ON DELETE CASCADE,
    idMateria        INT NOT NULL REFERENCES Materia(idMateria),
    horasSemanales   INT NOT NULL CHECK (horasSemanales > 0),
    fechaAsignacion  DATE NOT NULL DEFAULT CAST(GETDATE() AS DATE),
    activo           BIT  NOT NULL DEFAULT 1,
    CONSTRAINT UQ_DetalleMalla UNIQUE (idMalla, idMateria)
);

/* ==========================================================================
   4. PANITAS · Módulo 2: Inscripciones (CU05–CU09)
   ========================================================================== */
CREATE TABLE Inscripcion (
    idInscripcion          INT IDENTITY(1,1) PRIMARY KEY,
    idEstudiante           INT NOT NULL REFERENCES Estudiante(idPersona),
    idParalelo             INT NOT NULL REFERENCES Paralelo(idParalelo),
    idGestion              INT NOT NULL REFERENCES GestionAcademica(idGestion),
    idUsuarioRegistro      INT NOT NULL REFERENCES Usuario(idUsuario),
    fechaInscripcion       DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    estado                 NVARCHAR(20)  NOT NULL DEFAULT N'Pendiente' CHECK (estado IN (N'Pendiente', N'Activa', N'Anulada', N'Retirada')),
    pagoInicial            DECIMAL(10,2) NOT NULL DEFAULT 0 CHECK (pagoInicial >= 0),
    documentacionCompleta  BIT NOT NULL DEFAULT 0,
    motivoAnulacion        NVARCHAR(300) NULL,
    fechaAnulacion         DATETIME2(0)  NULL,
    CONSTRAINT CK_Inscripcion_Anulacion CHECK (estado <> N'Anulada' OR (motivoAnulacion IS NOT NULL AND fechaAnulacion IS NOT NULL))
);
-- Un estudiante solo puede tener una inscripción vigente por gestión
CREATE UNIQUE INDEX UX_Inscripcion_Vigente ON Inscripcion(idEstudiante, idGestion)
    WHERE estado IN (N'Pendiente', N'Activa');

CREATE TABLE Retiro (
    idRetiro            INT IDENTITY(1,1) PRIMARY KEY,
    idInscripcion       INT NOT NULL UNIQUE REFERENCES Inscripcion(idInscripcion),
    idUsuarioRegistro   INT NOT NULL REFERENCES Usuario(idUsuario),
    tipo                NVARCHAR(20)  NOT NULL CHECK (tipo IN (N'Retiro', N'Traslado')),
    fecha               DATE          NOT NULL,
    motivo              NVARCHAR(300) NOT NULL,
    institucionDestino  NVARCHAR(150) NULL
);

CREATE TABLE Constancia (
    idConstancia        INT IDENTITY(1,1) PRIMARY KEY,
    idInscripcion       INT NOT NULL REFERENCES Inscripcion(idInscripcion),
    nroConstancia       NVARCHAR(20)  NOT NULL UNIQUE,
    tipo                NVARCHAR(20)  NOT NULL CHECK (tipo IN (N'Inscripcion', N'Modificacion', N'Retiro')),
    codigoVerificacion  NVARCHAR(40)  NOT NULL UNIQUE,
    fechaEmision        DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    detalle             NVARCHAR(500) NULL
);

/* ==========================================================================
   5. LA ISLA · Calificaciones, tareas y asistencia (UC1–UC12)
   ========================================================================== */
CREATE TABLE Periodo (
    idPeriodo    INT IDENTITY(1,1) PRIMARY KEY,
    idGestion    INT NOT NULL REFERENCES GestionAcademica(idGestion),
    numero       INT NOT NULL CHECK (numero > 0),
    nombre       NVARCHAR(40) NOT NULL,
    fechaInicio  DATE NOT NULL,
    fechaFin     DATE NOT NULL,
    estado       NVARCHAR(20) NOT NULL DEFAULT N'Abierto' CHECK (estado IN (N'Abierto', N'Cerrado')),
    CONSTRAINT UQ_Periodo UNIQUE (idGestion, numero),
    CONSTRAINT CK_Periodo_Fechas CHECK (fechaInicio < fechaFin)
);

CREATE TABLE AsignacionDocente (
    idAsignacionDocente  INT IDENTITY(1,1) PRIMARY KEY,
    idDocente            INT NOT NULL REFERENCES Docente(idPersona),
    idMateria            INT NOT NULL REFERENCES Materia(idMateria),
    idParalelo           INT NOT NULL REFERENCES Paralelo(idParalelo),
    idGestion            INT NOT NULL REFERENCES GestionAcademica(idGestion),
    fechaInicio          DATE NOT NULL,
    fechaFin             DATE NULL,
    estado               NVARCHAR(20) NOT NULL DEFAULT N'Vigente' CHECK (estado IN (N'Vigente', N'Finalizada'))
);
-- Una materia de un paralelo tiene un solo docente vigente por gestión
CREATE UNIQUE INDEX UX_AsignacionDocente_Vigente ON AsignacionDocente(idMateria, idParalelo, idGestion)
    WHERE estado = N'Vigente';

CREATE TABLE BloqueHorario (
    idBloque             INT IDENTITY(1,1) PRIMARY KEY,
    idAsignacionDocente  INT NOT NULL REFERENCES AsignacionDocente(idAsignacionDocente),
    idEspacio            INT NULL REFERENCES Espacio(idEspacio),
    diaSemana            TINYINT NOT NULL CHECK (diaSemana BETWEEN 1 AND 7),  -- 1 = lunes
    horaInicio           TIME(0) NOT NULL,
    horaFin              TIME(0) NOT NULL,
    CONSTRAINT CK_Bloque_Horas CHECK (horaFin > horaInicio)
);

CREATE TABLE TipoEvaluacion (
    idTipoEvaluacion  INT IDENTITY(1,1) PRIMARY KEY,
    nombre            NVARCHAR(40) NOT NULL UNIQUE,
    ponderacion       DECIMAL(5,2) NOT NULL CHECK (ponderacion BETWEEN 0 AND 100)
);

CREATE TABLE Calificacion (
    idCalificacion       INT IDENTITY(1,1) PRIMARY KEY,
    idInscripcion        INT NOT NULL REFERENCES Inscripcion(idInscripcion),
    idAsignacionDocente  INT NOT NULL REFERENCES AsignacionDocente(idAsignacionDocente),
    idPeriodo            INT NOT NULL REFERENCES Periodo(idPeriodo),
    idTipoEvaluacion     INT NOT NULL REFERENCES TipoEvaluacion(idTipoEvaluacion),
    descripcion          NVARCHAR(150) NOT NULL,
    nota                 DECIMAL(5,2)  NOT NULL CHECK (nota BETWEEN 1 AND 100),   -- UC1: rango 1–100
    fechaRegistro        DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    estado               NVARCHAR(20)  NOT NULL DEFAULT N'Borrador' CHECK (estado IN (N'Borrador', N'Publicada')),
    observacion          NVARCHAR(300) NULL
);

CREATE TABLE Tarea (
    idTarea              INT IDENTITY(1,1) PRIMARY KEY,
    idAsignacionDocente  INT NOT NULL REFERENCES AsignacionDocente(idAsignacionDocente),
    titulo               NVARCHAR(150)  NOT NULL,
    descripcion          NVARCHAR(1000) NULL,
    fechaPublicacion     DATETIME2(0)   NOT NULL DEFAULT SYSDATETIME(),
    fechaEntrega         DATETIME2(0)   NOT NULL,
    esCalificada         BIT NOT NULL DEFAULT 1,
    estado               NVARCHAR(20) NOT NULL DEFAULT N'Publicada' CHECK (estado IN (N'Publicada', N'Cerrada', N'Anulada')),
    CONSTRAINT CK_Tarea_Fechas CHECK (fechaEntrega > fechaPublicacion)
);

CREATE TABLE EntregaTarea (
    idEntrega       INT IDENTITY(1,1) PRIMARY KEY,
    idTarea         INT NOT NULL REFERENCES Tarea(idTarea) ON DELETE CASCADE,
    idInscripcion   INT NOT NULL REFERENCES Inscripcion(idInscripcion),
    idCalificacion  INT NULL REFERENCES Calificacion(idCalificacion),
    estadoEntrega   NVARCHAR(20) NOT NULL DEFAULT N'Pendiente' CHECK (estadoEntrega IN (N'Pendiente', N'Entregado', N'FueraDePlazo', N'NoEntregado')),
    fechaEntrega    DATETIME2(0) NULL,
    observacion     NVARCHAR(300) NULL,
    CONSTRAINT UQ_EntregaTarea UNIQUE (idTarea, idInscripcion)
);
CREATE UNIQUE INDEX UX_EntregaTarea_Calificacion ON EntregaTarea(idCalificacion) WHERE idCalificacion IS NOT NULL;

CREATE TABLE SesionClase (
    idSesionClase      INT IDENTITY(1,1) PRIMARY KEY,
    idBloque           INT NOT NULL REFERENCES BloqueHorario(idBloque),
    idUsuarioRegistro  INT NOT NULL REFERENCES Usuario(idUsuario),
    fecha              DATE NOT NULL,
    horaRegistro       DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    estado             NVARCHAR(20) NOT NULL DEFAULT N'Registrada' CHECK (estado IN (N'Registrada', N'Cerrada')),
    CONSTRAINT UQ_SesionClase UNIQUE (idBloque, fecha)
);

CREATE TABLE AsistenciaEstudiante (
    idAsistencia   INT IDENTITY(1,1) PRIMARY KEY,
    idSesionClase  INT NOT NULL REFERENCES SesionClase(idSesionClase) ON DELETE CASCADE,
    idInscripcion  INT NOT NULL REFERENCES Inscripcion(idInscripcion),
    estado         NVARCHAR(20) NOT NULL DEFAULT N'Presente' CHECK (estado IN (N'Presente', N'Falta', N'Atraso')),
    horaLlegada    TIME(0) NULL,
    justificado    BIT NOT NULL DEFAULT 0,
    CONSTRAINT UQ_Asistencia UNIQUE (idSesionClase, idInscripcion)
);

CREATE TABLE Justificacion (
    idJustificacion    INT IDENTITY(1,1) PRIMARY KEY,
    idAsistencia       INT NOT NULL UNIQUE REFERENCES AsistenciaEstudiante(idAsistencia),
    idTutorPresenta    INT NULL REFERENCES Tutor(idPersona),
    idUsuarioValida    INT NULL REFERENCES Usuario(idUsuario),
    motivo             NVARCHAR(300) NOT NULL,
    fechaPresentacion  DATE NOT NULL,
    fechaRegistro      DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    estado             NVARCHAR(20) NOT NULL DEFAULT N'Pendiente' CHECK (estado IN (N'Pendiente', N'Aprobada', N'Rechazada'))
);

CREATE TABLE ArchivoAdjunto (
    idArchivo        INT IDENTITY(1,1) PRIMARY KEY,
    idTarea          INT NULL REFERENCES Tarea(idTarea),
    idJustificacion  INT NULL REFERENCES Justificacion(idJustificacion),
    nombre           NVARCHAR(150) NOT NULL,
    formato          NVARCHAR(10)  NOT NULL,
    tamanoBytes      BIGINT        NOT NULL CHECK (tamanoBytes > 0 AND tamanoBytes <= 10485760),  -- máx 10 MB
    ruta             NVARCHAR(300) NOT NULL,
    fechaSubida      DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT CK_Archivo_Origen CHECK ((idTarea IS NOT NULL AND idJustificacion IS NULL)
                                     OR (idTarea IS NULL AND idJustificacion IS NOT NULL))
);

CREATE TABLE SolicitudAutorizacion (
    idSolicitud           INT IDENTITY(1,1) PRIMARY KEY,
    idUsuarioSolicitante  INT NOT NULL REFERENCES Usuario(idUsuario),
    idUsuarioAprobador    INT NULL REFERENCES Usuario(idUsuario),
    idCalificacion        INT NULL REFERENCES Calificacion(idCalificacion),
    idSesionClase         INT NULL REFERENCES SesionClase(idSesionClase),
    idJustificacion       INT NULL REFERENCES Justificacion(idJustificacion),
    tipo                  NVARCHAR(30)  NOT NULL CHECK (tipo IN (N'ModificarNota', N'AsistenciaTardia', N'JustificacionFueraPlazo')),
    motivo                NVARCHAR(300) NOT NULL,
    valorPropuesto        NVARCHAR(100) NULL,
    estado                NVARCHAR(20)  NOT NULL DEFAULT N'Pendiente' CHECK (estado IN (N'Pendiente', N'Aprobada', N'Rechazada')),
    fechaSolicitud        DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    fechaRespuesta        DATETIME2(0)  NULL
);

CREATE TABLE ParametroAsistencia (
    idParametro             INT IDENTITY(1,1) PRIMARY KEY,
    idGestion               INT NOT NULL UNIQUE REFERENCES GestionAcademica(idGestion),
    maxFaltasMes            INT NOT NULL CHECK (maxFaltasMes >= 0),
    maxAtrasosMes           INT NOT NULL CHECK (maxAtrasosMes >= 0),
    toleranciaMinutos       INT NOT NULL CHECK (toleranciaMinutos >= 0),
    diasPlazoJustificacion  INT NOT NULL CHECK (diasPlazoJustificacion >= 0)
);

CREATE TABLE Boleta (
    idBoleta         INT IDENTITY(1,1) PRIMARY KEY,
    idInscripcion    INT NOT NULL REFERENCES Inscripcion(idInscripcion),
    idPeriodo        INT NOT NULL REFERENCES Periodo(idPeriodo),
    idUsuarioEmite   INT NOT NULL REFERENCES Usuario(idUsuario),
    fechaEmision     DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    esCopia          BIT NOT NULL DEFAULT 0,
    promedioGeneral  DECIMAL(5,2) NULL
);

CREATE TABLE DetalleBoleta (
    idDetalleBoleta  INT IDENTITY(1,1) PRIMARY KEY,
    idBoleta         INT NOT NULL REFERENCES Boleta(idBoleta) ON DELETE CASCADE,
    idMateria        INT NOT NULL REFERENCES Materia(idMateria),
    notaFinal        DECIMAL(5,2) NOT NULL,
    estadoMateria    NVARCHAR(20) NOT NULL CHECK (estadoMateria IN (N'Aprobado', N'Reprobado')),
    faltas           INT NOT NULL DEFAULT 0,
    atrasos          INT NOT NULL DEFAULT 0,
    CONSTRAINT UQ_DetalleBoleta UNIQUE (idBoleta, idMateria)
);

CREATE TABLE ReporteRendimiento (
    idReporte             INT IDENTITY(1,1) PRIMARY KEY,
    idParalelo            INT NOT NULL REFERENCES Paralelo(idParalelo),
    idMateria             INT NULL REFERENCES Materia(idMateria),
    idPeriodo             INT NOT NULL REFERENCES Periodo(idPeriodo),
    idUsuarioGenera       INT NOT NULL REFERENCES Usuario(idUsuario),
    fechaGeneracion       DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    promedioCurso         DECIMAL(5,2) NULL,
    cantidadAprobados     INT NOT NULL DEFAULT 0,
    cantidadReprobados    INT NOT NULL DEFAULT 0,
    porcentajeAsistencia  DECIMAL(5,2) NULL
);

/* ==========================================================================
   6. ESTRELLA · Libros y recursos didácticos (CU01–CU07)
   ========================================================================== */
CREATE TABLE Recurso (
    idRecurso      INT IDENTITY(1,1) PRIMARY KEY,
    codigo         NVARCHAR(20)  NOT NULL UNIQUE,
    nombre         NVARCHAR(150) NOT NULL,
    tipo           NVARCHAR(20)  NOT NULL CHECK (tipo IN (N'Libro', N'MaterialDidactico')),
    descripcion    NVARCHAR(400) NULL,
    estado         NVARCHAR(20)  NOT NULL DEFAULT N'Disponible' CHECK (estado IN (N'Disponible', N'Prestado', N'EnReparacion', N'Danado', N'Baja')),
    ubicacion      NVARCHAR(100) NULL,
    fechaRegistro  DATE NOT NULL DEFAULT CAST(GETDATE() AS DATE)
    -- cantidadTotal y cantidadDisponible son derivados: ver vw_RecursoDisponibilidad
);

CREATE TABLE Libro (
    idRecurso        INT PRIMARY KEY REFERENCES Recurso(idRecurso),
    autor            NVARCHAR(150) NOT NULL,
    isbn             NVARCHAR(20)  NULL,
    editorial        NVARCHAR(100) NULL,
    anioPublicacion  INT NULL
);

CREATE TABLE MaterialDidactico (
    idRecurso  INT PRIMARY KEY REFERENCES Recurso(idRecurso),
    idMateria  INT NULL REFERENCES Materia(idMateria),
    formato    NVARCHAR(50) NULL,
    nivel      NVARCHAR(20) NULL CHECK (nivel IN (N'Inicial', N'Primaria', N'Secundaria'))
);

CREATE TABLE Ejemplar (
    idEjemplar        INT IDENTITY(1,1) PRIMARY KEY,
    idRecurso         INT NOT NULL REFERENCES Recurso(idRecurso),
    codigoInventario  NVARCHAR(30) NOT NULL UNIQUE,
    estado            NVARCHAR(20) NOT NULL DEFAULT N'Disponible' CHECK (estado IN (N'Disponible', N'Prestado', N'EnReparacion', N'Danado', N'Perdido', N'Baja'))
);

CREATE TABLE Solicitud (
    idSolicitud           INT IDENTITY(1,1) PRIMARY KEY,
    idPersonaSolicitante  INT NOT NULL REFERENCES Persona(idPersona),
    idRecurso             INT NOT NULL REFERENCES Recurso(idRecurso),
    idPersonalAtiende     INT NULL REFERENCES Personal(idPersona),
    cantidadSolicitada    INT NOT NULL CHECK (cantidadSolicitada > 0),
    cantidadAprobada      INT NULL,
    tipoPrestamo          NVARCHAR(20) NOT NULL CHECK (tipoPrestamo IN (N'Sala', N'Aula', N'Domicilio')),
    fechaSolicitud        DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    fechaInicioUso        DATETIME2(0) NOT NULL,
    fechaFinSolicitada    DATETIME2(0) NOT NULL,
    estado                NVARCHAR(20) NOT NULL DEFAULT N'Pendiente' CHECK (estado IN (N'Pendiente', N'Aprobada', N'Rechazada')),
    motivoRechazo         NVARCHAR(300) NULL,
    CONSTRAINT CK_Solicitud_Fechas CHECK (fechaFinSolicitada > fechaInicioUso),
    CONSTRAINT CK_Solicitud_Cantidad CHECK (cantidadAprobada IS NULL OR cantidadAprobada BETWEEN 1 AND cantidadSolicitada),
    CONSTRAINT CK_Solicitud_Rechazo CHECK (estado <> N'Rechazada' OR motivoRechazo IS NOT NULL)
);

CREATE TABLE Prestamo (
    idPrestamo               INT IDENTITY(1,1) PRIMARY KEY,
    idSolicitud              INT NULL REFERENCES Solicitud(idSolicitud),
    idPersonaPrestatario     INT NOT NULL REFERENCES Persona(idPersona),
    idPersonalEntrega        INT NOT NULL REFERENCES Personal(idPersona),
    fechaPrestamo            DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    fechaDevolucionPrevista  DATETIME2(0) NOT NULL,
    fechaCierre              DATETIME2(0) NULL,
    estado                   NVARCHAR(20) NOT NULL DEFAULT N'Prestado' CHECK (estado IN (N'Prestado', N'Devuelto', N'DevueltoParcial', N'Vencido')),
    observaciones            NVARCHAR(400) NULL,
    CONSTRAINT CK_Prestamo_Fechas CHECK (fechaDevolucionPrevista > fechaPrestamo)
);
CREATE UNIQUE INDEX UX_Prestamo_Solicitud ON Prestamo(idSolicitud) WHERE idSolicitud IS NOT NULL;

CREATE TABLE DetallePrestamo (
    idDetallePrestamo  INT IDENTITY(1,1) PRIMARY KEY,
    idPrestamo         INT NOT NULL REFERENCES Prestamo(idPrestamo) ON DELETE CASCADE,
    idEjemplar         INT NOT NULL REFERENCES Ejemplar(idEjemplar),
    CONSTRAINT UQ_DetallePrestamo UNIQUE (idPrestamo, idEjemplar)
);

CREATE TABLE Devolucion (
    idDevolucion      INT IDENTITY(1,1) PRIMARY KEY,
    idPrestamo        INT NOT NULL REFERENCES Prestamo(idPrestamo),
    idPersonalRecibe  INT NOT NULL REFERENCES Personal(idPersona),
    fechaDevolucion   DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    observaciones     NVARCHAR(400) NULL
);

CREATE TABLE DetalleDevolucion (
    idDetalleDevolucion  INT IDENTITY(1,1) PRIMARY KEY,
    idDevolucion         INT NOT NULL REFERENCES Devolucion(idDevolucion) ON DELETE CASCADE,
    idDetallePrestamo    INT NOT NULL UNIQUE REFERENCES DetallePrestamo(idDetallePrestamo),
    resultado            NVARCHAR(20) NOT NULL CHECK (resultado IN (N'Bueno', N'Danado', N'Perdido')),
    observaciones        NVARCHAR(300) NULL
);

-- Multa = regla configurable (CU06); Restriccion = multa aplicada a una persona
CREATE TABLE Multa (
    idMulta          INT IDENTITY(1,1) PRIMARY KEY,
    nombre           NVARCHAR(100) NOT NULL UNIQUE,
    causa            NVARCHAR(20)  NOT NULL CHECK (causa IN (N'Retraso', N'Dano', N'Perdida')),
    tipoRestriccion  NVARCHAR(30)  NOT NULL CHECK (tipoRestriccion IN (N'SuspensionPrestamo', N'LimiteCantidad', N'ReposicionObligatoria')),
    duracionDias     INT NULL CHECK (duracionDias > 0),
    vigenteDesde     DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    activa           BIT NOT NULL DEFAULT 1
);

CREATE TABLE Restriccion (
    idRestriccion        INT IDENTITY(1,1) PRIMARY KEY,
    idPersona            INT NOT NULL REFERENCES Persona(idPersona),
    idMulta              INT NOT NULL REFERENCES Multa(idMulta),
    idDetalleDevolucion  INT NULL REFERENCES DetalleDevolucion(idDetalleDevolucion),
    motivoAplicado       NVARCHAR(300) NOT NULL,
    tipoRestriccion      NVARCHAR(30)  NOT NULL CHECK (tipoRestriccion IN (N'SuspensionPrestamo', N'LimiteCantidad', N'ReposicionObligatoria')),
    fechaInicio          DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    fechaFin             DATETIME2(0) NULL,
    estado               NVARCHAR(20) NOT NULL DEFAULT N'Vigente' CHECK (estado IN (N'Vigente', N'Finalizada', N'Anulada')),
    CONSTRAINT CK_Restriccion_Fechas CHECK (fechaFin IS NULL OR fechaFin > fechaInicio)
);
GO

/* ==========================================================================
   7. VISTAS (atributos derivados y consultas de los casos de uso)
   ========================================================================== */

-- Estrella: /cantidadTotal y /cantidadDisponible de Recurso
CREATE VIEW vw_RecursoDisponibilidad AS
SELECT r.idRecurso, r.codigo, r.nombre, r.tipo, r.estado,
       COUNT(CASE WHEN e.estado <> N'Baja' THEN 1 END)        AS cantidadTotal,
       COUNT(CASE WHEN e.estado = N'Disponible' THEN 1 END)   AS cantidadDisponible
FROM Recurso r
LEFT JOIN Ejemplar e ON e.idRecurso = r.idRecurso
GROUP BY r.idRecurso, r.codigo, r.nombre, r.tipo, r.estado;
GO

-- Estrella CU04/CU05: historial de préstamos con /cantidad
CREATE VIEW vw_HistorialPrestamos AS
SELECT p.idPrestamo, p.fechaPrestamo, p.fechaDevolucionPrevista, p.fechaCierre, p.estado,
       pe.idPersona, pe.nombres + N' ' + pe.apellidos AS prestatario,
       r.idRecurso, r.nombre AS recurso,
       COUNT(dp.idDetallePrestamo) AS cantidad
FROM Prestamo p
JOIN Persona pe          ON pe.idPersona = p.idPersonaPrestatario
JOIN DetallePrestamo dp  ON dp.idPrestamo = p.idPrestamo
JOIN Ejemplar e          ON e.idEjemplar = dp.idEjemplar
JOIN Recurso r           ON r.idRecurso = e.idRecurso
GROUP BY p.idPrestamo, p.fechaPrestamo, p.fechaDevolucionPrevista, p.fechaCierre, p.estado,
         pe.idPersona, pe.nombres, pe.apellidos, r.idRecurso, r.nombre;
GO

-- Panitas CU05/CU06: cupos disponibles por paralelo y gestión
CREATE VIEW vw_CuposParalelo AS
SELECT g.idGestion, g.anio, c.idCurso, c.nombre AS curso, pa.idParalelo, pa.letra, t.nombre AS turno,
       pa.cupoMaximo,
       COUNT(i.idInscripcion) AS inscritos,
       pa.cupoMaximo - COUNT(i.idInscripcion) AS cuposDisponibles
FROM Paralelo pa
JOIN Curso c   ON c.idCurso = pa.idCurso
JOIN Turno t   ON t.idTurno = pa.idTurno
CROSS JOIN GestionAcademica g
LEFT JOIN Inscripcion i ON i.idParalelo = pa.idParalelo AND i.idGestion = g.idGestion
                       AND i.estado IN (N'Pendiente', N'Activa')
WHERE pa.activo = 1
GROUP BY g.idGestion, g.anio, c.idCurso, c.nombre, pa.idParalelo, pa.letra, t.nombre, pa.cupoMaximo;
GO

-- Panitas CU09: estudiantes inscritos por gestión / curso / paralelo
CREATE VIEW vw_EstudiantesInscritos AS
SELECT g.anio, c.nombre AS curso, pa.letra AS paralelo, t.nombre AS turno,
       e.codigoRude, p.ci, p.apellidos, p.nombres, i.idInscripcion, i.estado AS estadoInscripcion,
       i.idGestion, c.idCurso, pa.idParalelo, e.idPersona AS idEstudiante
FROM Inscripcion i
JOIN Estudiante e       ON e.idPersona = i.idEstudiante
JOIN Persona p          ON p.idPersona = e.idPersona
JOIN Paralelo pa        ON pa.idParalelo = i.idParalelo
JOIN Curso c            ON c.idCurso = pa.idCurso
JOIN Turno t            ON t.idTurno = pa.idTurno
JOIN GestionAcademica g ON g.idGestion = i.idGestion;
GO

-- Panitas CU04: malla curricular
CREATE VIEW vw_MallaCurricular AS
SELECT g.anio, c.nombre AS curso, pa.letra AS paralelo, m.estado AS estadoMalla,
       ma.codigo, ma.nombre AS materia, dm.horasSemanales, dm.activo
FROM MallaCurricular m
JOIN GestionAcademica g ON g.idGestion = m.idGestion
JOIN Paralelo pa        ON pa.idParalelo = m.idParalelo
JOIN Curso c            ON c.idCurso = pa.idCurso
JOIN DetalleMalla dm    ON dm.idMalla = m.idMalla
JOIN Materia ma         ON ma.idMateria = dm.idMateria;
GO

-- La Isla UC8/UC9: promedio ponderado publicado por estudiante, materia y periodo
CREATE VIEW vw_PromedioMateriaPeriodo AS
SELECT ca.idInscripcion, ad.idMateria, ca.idPeriodo,
       CAST(SUM(ca.nota * te.ponderacion) / NULLIF(SUM(te.ponderacion), 0) AS DECIMAL(5,2)) AS promedio,
       COUNT(*) AS cantidadNotas
FROM Calificacion ca
JOIN AsignacionDocente ad ON ad.idAsignacionDocente = ca.idAsignacionDocente
JOIN TipoEvaluacion te    ON te.idTipoEvaluacion = ca.idTipoEvaluacion
WHERE ca.estado = N'Publicada'
GROUP BY ca.idInscripcion, ad.idMateria, ca.idPeriodo;
GO

-- La Isla UC11: faltas y atrasos por estudiante y mes (justificadas / no justificadas)
CREATE VIEW vw_AsistenciaMensual AS
SELECT ae.idInscripcion, YEAR(s.fecha) AS anio, MONTH(s.fecha) AS mes,
       SUM(CASE WHEN ae.estado = N'Falta'  AND ae.justificado = 0 THEN 1 ELSE 0 END) AS faltasSinJustificar,
       SUM(CASE WHEN ae.estado = N'Falta'  AND ae.justificado = 1 THEN 1 ELSE 0 END) AS faltasJustificadas,
       SUM(CASE WHEN ae.estado = N'Atraso' AND ae.justificado = 0 THEN 1 ELSE 0 END) AS atrasosSinJustificar,
       SUM(CASE WHEN ae.estado = N'Atraso' AND ae.justificado = 1 THEN 1 ELSE 0 END) AS atrasosJustificados
FROM AsistenciaEstudiante ae
JOIN SesionClase s ON s.idSesionClase = ae.idSesionClase
GROUP BY ae.idInscripcion, YEAR(s.fecha), MONTH(s.fecha);
GO

/* ==========================================================================
   8. PROCEDIMIENTOS (Panitas CU07 y CU08)
   ========================================================================== */

-- CU07: Anular inscripción (solo antes del inicio de clases de la gestión)
CREATE PROCEDURE sp_AnularInscripcion
    @idInscripcion INT,
    @motivo        NVARCHAR(300),
    @idUsuario     INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @estado NVARCHAR(20), @inicioClases DATE;

    SELECT @estado = i.estado, @inicioClases = g.fechaInicioClases
    FROM Inscripcion i
    JOIN GestionAcademica g ON g.idGestion = i.idGestion
    WHERE i.idInscripcion = @idInscripcion;

    IF @estado IS NULL
        THROW 50001, N'La inscripción no existe.', 1;
    IF @estado NOT IN (N'Pendiente', N'Activa')
        THROW 50002, N'Solo se puede anular una inscripción pendiente o activa.', 1;
    IF CAST(GETDATE() AS DATE) >= @inicioClases
        THROW 50003, N'No se puede anular: las clases de la gestión ya iniciaron (use Registrar retiro).', 1;
    IF @motivo IS NULL OR LEN(LTRIM(RTRIM(@motivo))) = 0
        THROW 50004, N'Debe indicar el motivo de la anulación.', 1;

    BEGIN TRANSACTION;
        UPDATE Inscripcion
        SET estado = N'Anulada', motivoAnulacion = @motivo, fechaAnulacion = SYSDATETIME()
        WHERE idInscripcion = @idInscripcion;

        INSERT INTO Auditoria (idUsuario, accion, entidad, idRegistro, campo, valorAnterior, valorNuevo, motivo)
        VALUES (@idUsuario, N'Anular', N'Inscripcion', @idInscripcion, N'estado', @estado, N'Anulada', @motivo);
    COMMIT TRANSACTION;
END
GO

-- CU08: Registrar retiro / traslado (conserva notas, elimina historial de comportamiento)
CREATE PROCEDURE sp_RegistrarRetiro
    @idInscripcion      INT,
    @tipo               NVARCHAR(20),
    @motivo             NVARCHAR(300),
    @institucionDestino NVARCHAR(150) = NULL,
    @idUsuario          INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @estado NVARCHAR(20), @idEstudiante INT, @idRetiro INT;

    SELECT @estado = estado, @idEstudiante = idEstudiante
    FROM Inscripcion WHERE idInscripcion = @idInscripcion;

    IF @estado IS NULL
        THROW 50011, N'La inscripción no existe.', 1;
    IF @estado <> N'Activa'
        THROW 50012, N'Solo se puede retirar a un estudiante con inscripción activa.', 1;
    IF @tipo = N'Traslado' AND @institucionDestino IS NULL
        THROW 50013, N'Para un traslado debe indicar la institución de destino.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;
            INSERT INTO Retiro (idInscripcion, idUsuarioRegistro, tipo, fecha, motivo, institucionDestino)
            VALUES (@idInscripcion, @idUsuario, @tipo, CAST(GETDATE() AS DATE), @motivo, @institucionDestino);
            SET @idRetiro = SCOPE_IDENTITY();

            UPDATE Inscripcion SET estado = N'Retirada' WHERE idInscripcion = @idInscripcion;

            UPDATE Estudiante
            SET estado = CASE WHEN @tipo = N'Traslado' THEN N'Trasladado' ELSE N'Retirado' END
            WHERE idPersona = @idEstudiante;

            -- Requisito de la entrevista: se guarda el historial de notas, NO el de comportamiento
            DELETE FROM Comportamiento WHERE idEstudiante = @idEstudiante;

            INSERT INTO Constancia (idInscripcion, nroConstancia, tipo, codigoVerificacion, detalle)
            VALUES (@idInscripcion,
                    N'RET-' + RIGHT(N'00000' + CAST(@idRetiro AS NVARCHAR(10)), 5),
                    N'Retiro',
                    CONVERT(NVARCHAR(40), NEWID()),
                    N'Constancia de ' + LOWER(@tipo) + N'. Motivo: ' + @motivo);

            INSERT INTO Auditoria (idUsuario, accion, entidad, idRegistro, campo, valorAnterior, valorNuevo, motivo)
            VALUES (@idUsuario, N'CambiarEstado', N'Inscripcion', @idInscripcion, N'estado', @estado, N'Retirada', @motivo);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ==========================================================================
   9. DATOS
   ========================================================================== */

-- Rol  -- [SIMULADO] datos de prueba de otro módulo
INSERT INTO Rol (nombre) VALUES
    (N'Director'),
    (N'Subdirector'),
    (N'Secretario'),
    (N'Docente'),
    (N'Administrativo'),
    (N'Bibliotecario'),
    (N'Estudiante'),
    (N'Tutor');
-- Persona
INSERT INTO Persona (ci, nombres, apellidos, fechaNacimiento, sexo, telefono, correo, direccion) VALUES
    (N'4512378', N'María Elena', N'Quiroga Salinas', N'1975-04-12', N'F', N'71234567', N'direccion@colegio.edu.bo', N'Av. Busch 123'),
    (N'5623148', N'Jorge', N'Mamani Choque', N'1988-09-03', N'M', N'72345678', N'secretaria@colegio.edu.bo', N'C. Sucre 45'),
    (N'6234789', N'Lucía', N'Fernández Rojas', N'1985-01-22', N'F', N'73456789', N'lfernandez@colegio.edu.bo', N'C. Bolívar 210'),
    (N'6789123', N'Ramiro', N'Gutiérrez Vaca', N'1980-06-15', N'M', N'74567890', N'rgutierrez@colegio.edu.bo', N'Av. Cañoto 77'),
    (N'7012345', N'Patricia', N'Suárez Lima', N'1990-11-30', N'F', N'75678901', N'psuarez@colegio.edu.bo', N'C. Ayacucho 9'),
    (N'7345612', N'Carmen', N'Vargas Paz', N'1978-02-08', N'F', N'76789012', N'biblioteca@colegio.edu.bo', N'C. Junín 300'),
    (N'7456123', N'Daniel', N'Rojas Arce', N'1992-07-19', N'M', N'77890123', N'drojas@colegio.edu.bo', N'Av. Grigotá 15'),
    (N'13456781', N'Valentina', N'Pérez Soliz', N'2013-03-14', N'F', NULL, NULL, N'B. Equipetrol'),
    (N'13456782', N'Mateo', N'Pérez Soliz', N'2013-03-14', N'M', NULL, NULL, N'B. Equipetrol'),
    (N'13456783', N'Camila', N'Rocha Ibáñez', N'2013-08-21', N'F', NULL, NULL, N'B. Hamacas'),
    (N'13456784', N'Sebastián', N'López Cuéllar', N'2013-05-02', N'M', NULL, NULL, N'B. Urbarí'),
    (N'13456785', N'Diego', N'Torres Méndez', N'2012-12-10', N'M', NULL, NULL, N'B. Las Palmas'),
    (N'13456786', N'Sofía', N'Aguilar Ortiz', N'2013-10-27', N'F', NULL, NULL, N'B. Sirari'),
    (N'3456781', N'Ricardo', N'Pérez Antelo', N'1982-02-11', N'M', N'70011223', N'rperez@gmail.com', N'B. Equipetrol'),
    (N'3456782', N'Ana María', N'Ibáñez Roca', N'1985-07-04', N'F', N'70022334', N'aibanez@gmail.com', N'B. Hamacas'),
    (N'3456783', N'Gustavo', N'López Durán', N'1979-09-19', N'M', N'70033445', N'glopez@gmail.com', N'B. Urbarí'),
    (N'3456784', N'Rosa', N'Méndez Flores', N'1984-12-01', N'F', N'70044556', NULL, N'B. Las Palmas');
-- Usuario  -- [SIMULADO] datos de prueba de otro módulo
INSERT INTO Usuario (idPersona, idRol, nombreUsuario, contrasenaHash, estado) VALUES
    (1, 1, N'mquiroga', N'HASH_SIMULADO', N'Activo'),
    (2, 3, N'jmamani', N'HASH_SIMULADO', N'Activo'),
    (3, 4, N'lfernandez', N'HASH_SIMULADO', N'Activo'),
    (4, 4, N'rgutierrez', N'HASH_SIMULADO', N'Activo'),
    (5, 4, N'psuarez', N'HASH_SIMULADO', N'Activo'),
    (6, 6, N'cvargas', N'HASH_SIMULADO', N'Activo'),
    (7, 5, N'drojas', N'HASH_SIMULADO', N'Activo'),
    (14, 8, N'rperez', N'HASH_SIMULADO', N'Activo'),
    (8, 7, N'vperez', N'HASH_SIMULADO', N'Activo');
-- Personal  -- [SIMULADO] datos de prueba de otro módulo
INSERT INTO Personal (idPersona, codigoEmpleado, tipoPersonal, estado) VALUES
    (1, N'EMP-001', N'Directivo', N'Activo'),
    (2, N'EMP-002', N'Administrativo', N'Activo'),
    (3, N'EMP-003', N'Docente', N'Activo'),
    (4, N'EMP-004', N'Docente', N'Activo'),
    (5, N'EMP-005', N'Docente', N'Activo'),
    (6, N'EMP-006', N'Apoyo', N'Activo'),
    (7, N'EMP-007', N'Administrativo', N'Activo');
-- Docente  -- [SIMULADO] datos de prueba de otro módulo
INSERT INTO Docente (idPersona, especialidad) VALUES
    (3, N'Matemática'),
    (4, N'Lenguaje y Literatura'),
    (5, N'Biología');
-- Espacio  -- [SIMULADO] datos de prueba de otro módulo
INSERT INTO Espacio (nombre, capacidad) VALUES
    (N'Aula 101', 35),
    (N'Aula 102', 35),
    (N'Laboratorio de Ciencias', 25),
    (N'Biblioteca', 40);
-- Estudiante
INSERT INTO Estudiante (idPersona, codigoRude, fechaIngreso, estado) VALUES
    (8, N'RUDE-80001', N'2020-02-03', N'Activo'),
    (9, N'RUDE-80002', N'2020-02-03', N'Activo'),
    (10, N'RUDE-80003', N'2021-02-01', N'Activo'),
    (11, N'RUDE-80004', N'2020-02-03', N'Activo'),
    (12, N'RUDE-80005', N'2019-02-04', N'Trasladado'),
    (13, N'RUDE-80006', N'2026-01-20', N'Activo');
-- Tutor
INSERT INTO Tutor (idPersona, ocupacion, telefonoAlternativo) VALUES
    (14, N'Ingeniero civil', N'33445566'),
    (15, N'Contadora', NULL),
    (16, N'Comerciante', N'33556677'),
    (17, N'Enfermera', NULL);
-- EstudianteTutor
INSERT INTO EstudianteTutor (idEstudiante, idTutor, parentesco, esTutorLegal, esContactoPrincipal) VALUES
    (8, 14, N'Padre', 1, 1),
    (9, 14, N'Padre', 1, 1),
    (10, 15, N'Madre', 1, 1),
    (11, 16, N'Padre', 1, 1),
    (12, 17, N'Madre', 1, 1),
    (13, 17, N'Tía', 0, 1);
-- Comportamiento  -- [SIMULADO] datos de prueba de otro módulo
INSERT INTO Comportamiento (idEstudiante, fecha, descripcion) VALUES
    (10, N'2026-10-14 10:20:00', N'Discusión verbal con un compañero durante el recreo.'),
    (10, N'2026-11-05 08:10:00', N'Llegó tarde por tercera vez en la semana.'),
    (9, N'2026-09-22 11:00:00', N'No trajo material de trabajo.');
-- Turno
INSERT INTO Turno (nombre, horaInicio, horaFin) VALUES
    (N'Manana', N'07:30', N'12:30'),
    (N'Tarde', N'13:30', N'18:30'),
    (N'Noche', N'19:00', N'22:00');
-- AreaAcademica
INSERT INTO AreaAcademica (nombre, descripcion) VALUES
    (N'Ciencias Exactas', N'Matemática y afines'),
    (N'Comunicación y Lenguajes', N'Lenguaje, literatura e idiomas'),
    (N'Ciencias Naturales', N'Biología, física y química'),
    (N'Ciencias Sociales', N'Historia, geografía y cívica');
-- GestionAcademica
INSERT INTO GestionAcademica (anio, fechaInicio, fechaInicioClases, fechaFin, estado) VALUES
    (2026, N'2026-01-19', N'2026-02-02', N'2026-12-11', N'EnCurso'),
    (2027, N'2027-01-18', N'2027-02-01', N'2027-12-10', N'Planificada');
-- Curso
INSERT INTO Curso (nivel, grado, nombre, activo) VALUES
    (N'Secundaria', 1, N'1ro de Secundaria', 1),
    (N'Secundaria', 2, N'2do de Secundaria', 1),
    (N'Primaria', 6, N'6to de Primaria', 1);
-- Paralelo
INSERT INTO Paralelo (idCurso, idTurno, letra, cupoMaximo, activo) VALUES
    (1, 1, N'A', 30, 1),
    (1, 1, N'B', 30, 1),
    (2, 1, N'A', 30, 1),
    (3, 2, N'A', 25, 1);
-- Materia
INSERT INTO Materia (idAreaAcademica, codigo, nombre, descripcion, cargaHorariaSemanal, activo) VALUES
    (1, N'MAT-101', N'Matemática', N'Álgebra, geometría y aritmética', 6, 1),
    (2, N'LEN-101', N'Lenguaje', N'Comprensión lectora y redacción', 5, 1),
    (3, N'CNT-101', N'Ciencias Naturales', N'Biología general', 4, 1),
    (4, N'SOC-101', N'Ciencias Sociales', N'Historia de Bolivia', 4, 1);
-- MallaCurricular
INSERT INTO MallaCurricular (idGestion, idParalelo, estado) VALUES
    (1, 1, N'Vigente'),
    (1, 2, N'Vigente'),
    (1, 3, N'Borrador');
-- DetalleMalla
INSERT INTO DetalleMalla (idMalla, idMateria, horasSemanales, fechaAsignacion, activo) VALUES
    (1, 1, 6, N'2026-01-20', 1),
    (1, 2, 5, N'2026-01-20', 1),
    (1, 3, 4, N'2026-01-20', 1),
    (1, 4, 4, N'2026-01-20', 1),
    (2, 1, 6, N'2026-01-20', 1),
    (2, 2, 5, N'2026-01-20', 1),
    (2, 3, 4, N'2026-01-20', 1),
    (3, 1, 6, N'2026-01-21', 1),
    (3, 2, 5, N'2026-01-21', 1);
-- Inscripcion
INSERT INTO Inscripcion (idEstudiante, idParalelo, idGestion, idUsuarioRegistro, fechaInscripcion, estado, pagoInicial, documentacionCompleta, motivoAnulacion, fechaAnulacion) VALUES
    (8, 1, 1, 7, N'2026-01-20 09:00:00', N'Activa', 350.0, 1, NULL, NULL),
    (9, 1, 1, 7, N'2026-01-20 09:15:00', N'Activa', 350.0, 1, NULL, NULL),
    (10, 1, 1, 7, N'2026-01-21 10:00:00', N'Activa', 350.0, 0, NULL, NULL),
    (11, 2, 1, 7, N'2026-01-21 10:30:00', N'Activa', 350.0, 1, NULL, NULL),
    (12, 3, 1, 7, N'2026-01-22 11:00:00', N'Retirada', 350.0, 1, NULL, NULL),
    (13, 1, 1, 7, N'2026-01-26 08:40:00', N'Anulada', 0.0, 0, N'Inscripción duplicada por error de registro', N'2026-01-28 15:00:00');
-- Retiro
INSERT INTO Retiro (idInscripcion, idUsuarioRegistro, tipo, fecha, motivo, institucionDestino) VALUES
    (5, 1, N'Traslado', N'2026-07-10', N'Cambio de domicilio de la familia', N'Colegio La Salle - Cochabamba');
-- Constancia
INSERT INTO Constancia (idInscripcion, nroConstancia, tipo, codigoVerificacion, fechaEmision, detalle) VALUES
    (1, N'INS-00001', N'Inscripcion', N'A1B2-C3D4-0001', N'2026-01-20 09:05:00', N'Inscripción a 1ro de Secundaria A - Mañana'),
    (5, N'RET-00001', N'Retiro', N'A1B2-C3D4-0002', N'2026-07-10 12:00:00', N'Constancia de traslado');
-- Periodo
INSERT INTO Periodo (idGestion, numero, nombre, fechaInicio, fechaFin, estado) VALUES
    (1, 1, N'Primer Trimestre', N'2026-02-02', N'2026-05-15', N'Cerrado'),
    (1, 2, N'Segundo Trimestre', N'2026-05-18', N'2026-08-28', N'Cerrado'),
    (1, 3, N'Tercer Trimestre', N'2026-08-31', N'2026-12-11', N'Abierto');
-- AsignacionDocente
INSERT INTO AsignacionDocente (idDocente, idMateria, idParalelo, idGestion, fechaInicio, fechaFin, estado) VALUES
    (3, 1, 1, 1, N'2026-02-02', NULL, N'Vigente'),
    (4, 2, 1, 1, N'2026-02-02', NULL, N'Vigente'),
    (5, 3, 1, 1, N'2026-02-02', NULL, N'Vigente'),
    (3, 1, 2, 1, N'2026-02-02', NULL, N'Vigente'),
    (4, 2, 2, 1, N'2026-02-02', NULL, N'Vigente'),
    (3, 1, 3, 1, N'2026-02-02', NULL, N'Vigente');
-- BloqueHorario
INSERT INTO BloqueHorario (idAsignacionDocente, idEspacio, diaSemana, horaInicio, horaFin) VALUES
    (1, 1, 1, N'07:30', N'09:00'),
    (1, 1, 3, N'07:30', N'09:00'),
    (2, 1, 2, N'09:15', N'10:45'),
    (3, 3, 4, N'07:30', N'09:00'),
    (4, 2, 1, N'07:30', N'09:00'),
    (6, 2, 2, N'07:30', N'09:00');
-- TipoEvaluacion
INSERT INTO TipoEvaluacion (nombre, ponderacion) VALUES
    (N'Examen', 40),
    (N'Práctica', 30),
    (N'Tarea', 30);
-- Calificacion
INSERT INTO Calificacion (idInscripcion, idAsignacionDocente, idPeriodo, idTipoEvaluacion, descripcion, nota, fechaRegistro, estado, observacion) VALUES
    (1, 1, 3, 1, N'Examen 3er trimestre', 88, N'2026-11-25 10:00:00', N'Publicada', NULL),
    (2, 1, 3, 1, N'Examen 3er trimestre', 64, N'2026-11-25 10:00:00', N'Publicada', NULL),
    (3, 1, 3, 1, N'Examen 3er trimestre', 45, N'2026-11-25 10:00:00', N'Publicada', N'Debe reforzar'),
    (1, 1, 3, 3, N'Tarea: ecuaciones', 95, N'2026-11-28 18:00:00', N'Publicada', NULL),
    (2, 1, 3, 3, N'Tarea: ecuaciones', 70, N'2026-11-28 18:00:00', N'Publicada', N'Entregó fuera de plazo'),
    (1, 2, 3, 2, N'Práctica de redacción', 82, N'2026-12-01 11:00:00', N'Borrador', NULL),
    (1, 1, 2, 1, N'Examen 2do trimestre', 85, N'2026-08-20 10:00:00', N'Publicada', N'Nota corregida'),
    (2, 1, 2, 1, N'Examen 2do trimestre', 71, N'2026-08-20 10:00:00', N'Publicada', NULL),
    (5, 6, 1, 1, N'Examen 1er trimestre', 72, N'2026-05-08 10:00:00', N'Publicada', NULL);
-- Tarea
INSERT INTO Tarea (idAsignacionDocente, titulo, descripcion, fechaPublicacion, fechaEntrega, esCalificada, estado) VALUES
    (1, N'Ejercicios de ecuaciones lineales', N'Resolver los ejercicios 1 al 20 de la guía.', N'2026-11-20 08:00:00', N'2026-11-27 23:59:00', 1, N'Cerrada'),
    (2, N'Ensayo: mi lugar favorito', N'Ensayo de 2 páginas con introducción, desarrollo y conclusión.', N'2026-12-01 09:00:00', N'2026-12-08 23:59:00', 1, N'Publicada');
-- EntregaTarea
INSERT INTO EntregaTarea (idTarea, idInscripcion, idCalificacion, estadoEntrega, fechaEntrega, observacion) VALUES
    (1, 1, 4, N'Entregado', N'2026-11-26 20:15:00', NULL),
    (1, 2, 5, N'FueraDePlazo', N'2026-11-28 09:30:00', N'Entregó un día tarde'),
    (1, 3, NULL, N'NoEntregado', NULL, N'Sin entrega'),
    (2, 1, NULL, N'Pendiente', NULL, NULL),
    (2, 2, NULL, N'Pendiente', NULL, NULL),
    (2, 3, NULL, N'Pendiente', NULL, NULL);
-- SesionClase
INSERT INTO SesionClase (idBloque, idUsuarioRegistro, fecha, horaRegistro, estado) VALUES
    (1, 3, N'2026-11-30', N'2026-11-30 07:40:00', N'Cerrada'),
    (2, 3, N'2026-12-02', N'2026-12-02 07:42:00', N'Registrada');
-- AsistenciaEstudiante
INSERT INTO AsistenciaEstudiante (idSesionClase, idInscripcion, estado, horaLlegada, justificado) VALUES
    (1, 1, N'Presente', N'07:28', 0),
    (1, 2, N'Atraso', N'07:50', 0),
    (1, 3, N'Falta', NULL, 1),
    (2, 1, N'Presente', N'07:25', 0),
    (2, 2, N'Atraso', N'07:55', 0),
    (2, 3, N'Falta', NULL, 0);
-- Justificacion
INSERT INTO Justificacion (idAsistencia, idTutorPresenta, idUsuarioValida, motivo, fechaPresentacion, fechaRegistro, estado) VALUES
    (3, 15, 3, N'Cita médica (certificado adjunto)', N'2026-12-01', N'2026-12-01 08:30:00', N'Aprobada');
-- ArchivoAdjunto
INSERT INTO ArchivoAdjunto (idTarea, idJustificacion, nombre, formato, tamanoBytes, ruta, fechaSubida) VALUES
    (1, NULL, N'guia_ecuaciones.pdf', N'pdf', 245760, N'/archivos/tareas/1/guia_ecuaciones.pdf', N'2026-11-20 08:00:00'),
    (NULL, 1, N'certificado_medico.jpg', N'jpg', 512000, N'/archivos/justificaciones/1/certificado_medico.jpg', N'2026-12-01 08:30:00');
-- SolicitudAutorizacion
INSERT INTO SolicitudAutorizacion (idUsuarioSolicitante, idUsuarioAprobador, idCalificacion, idSesionClase, idJustificacion, tipo, motivo, valorPropuesto, estado, fechaSolicitud, fechaRespuesta) VALUES
    (3, 1, 7, NULL, NULL, N'ModificarNota', N'Error de transcripción en el examen (periodo cerrado)', N'85', N'Aprobada', N'2026-09-02 10:00:00', N'2026-09-02 16:00:00'),
    (3, NULL, NULL, 2, NULL, N'AsistenciaTardia', N'Se registró la asistencia al día siguiente por falla de red', NULL, N'Pendiente', N'2026-12-03 08:00:00', NULL);
-- ParametroAsistencia
INSERT INTO ParametroAsistencia (idGestion, maxFaltasMes, maxAtrasosMes, toleranciaMinutos, diasPlazoJustificacion) VALUES
    (1, 3, 3, 10, 5);
-- Boleta
INSERT INTO Boleta (idInscripcion, idPeriodo, idUsuarioEmite, fechaEmision, esCopia, promedioGeneral) VALUES
    (1, 2, 2, N'2026-09-01 09:00:00', 0, 85.0),
    (2, 2, 2, N'2026-09-01 09:00:00', 0, 71.0);
-- DetalleBoleta
INSERT INTO DetalleBoleta (idBoleta, idMateria, notaFinal, estadoMateria, faltas, atrasos) VALUES
    (1, 1, 85, N'Aprobado', 1, 0),
    (2, 1, 71, N'Aprobado', 0, 2);
-- ReporteRendimiento
INSERT INTO ReporteRendimiento (idParalelo, idMateria, idPeriodo, idUsuarioGenera, fechaGeneracion, promedioCurso, cantidadAprobados, cantidadReprobados, porcentajeAsistencia) VALUES
    (1, 1, 3, 1, N'2026-12-02 17:00:00', 72.4, 2, 1, 75.0);
-- Notificacion
INSERT INTO Notificacion (idPersonaDestino, tipo, asunto, mensaje, canal, fechaCreacion, fechaEnvio, estado, intentos, entidadReferencia, idReferencia) VALUES
    (15, N'FaltasRecurrentes', N'Faltas recurrentes de Camila Rocha', N'Camila Rocha (1ro de Secundaria A) acumula faltas en el mes. Comuníquese con dirección.', N'Correo', N'2026-12-02 08:00:00', N'2026-12-02 08:00:05', N'Enviada', 1, N'Inscripcion', 3),
    (14, N'ModificacionInscripcion', N'Actualización de datos de inscripción', N'Se actualizaron los datos de contacto en la inscripción de Valentina Pérez.', N'Sistema', N'2026-12-01 12:00:00', NULL, N'Pendiente', 0, N'Inscripcion', 1),
    (8, N'AlertaDevolucion', N'Préstamo vencido', N'Tu préstamo del libro Álgebra de Baldor venció el 27/11/2026. Devuélvelo en biblioteca.', N'Sistema', N'2026-11-28 07:00:00', N'2026-11-28 07:00:02', N'Leida', 1, N'Prestamo', 2);
-- Auditoria
INSERT INTO Auditoria (idUsuario, fechaHora, accion, entidad, idRegistro, campo, valorAnterior, valorNuevo, motivo) VALUES
    (3, N'2026-09-02 16:05:00', N'Modificar', N'Calificacion', 7, N'nota', N'80', N'85', N'Error de transcripción'),
    (1, N'2026-01-28 15:00:00', N'Anular', N'Inscripcion', 6, N'estado', N'Pendiente', N'Anulada', N'Inscripción duplicada por error de registro'),
    (1, N'2026-07-10 12:00:00', N'CambiarEstado', N'Inscripcion', 5, N'estado', N'Activa', N'Retirada', N'Cambio de domicilio de la familia');
-- Recurso
INSERT INTO Recurso (codigo, nombre, tipo, descripcion, estado, ubicacion, fechaRegistro) VALUES
    (N'LIB-001', N'Álgebra de Baldor', N'Libro', N'Texto de consulta de álgebra', N'Disponible', N'Estante A-1', N'2025-03-10'),
    (N'LIB-002', N'Cien años de soledad', N'Libro', N'Novela - plan lector', N'Disponible', N'Estante B-3', N'2025-03-10'),
    (N'MD-001', N'Microscopio escolar', N'MaterialDidactico', N'Microscopio óptico 400x', N'Disponible', N'Laboratorio - armario 2', N'2025-04-02'),
    (N'MD-002', N'Mapa político de Bolivia', N'MaterialDidactico', N'Lámina mural 120x90 cm', N'Disponible', N'Depósito de material', N'2025-04-02');
-- Libro
INSERT INTO Libro (idRecurso, autor, isbn, editorial, anioPublicacion) VALUES
    (1, N'Aurelio Baldor', N'978-607-438-200-0', N'Grupo Editorial Patria', 2017),
    (2, N'Gabriel García Márquez', N'978-030-747-472-8', N'Sudamericana', 1967);
-- MaterialDidactico
INSERT INTO MaterialDidactico (idRecurso, idMateria, formato, nivel) VALUES
    (3, 3, N'Equipo', N'Secundaria'),
    (4, 4, N'Lámina', N'Primaria');
-- Ejemplar
INSERT INTO Ejemplar (idRecurso, codigoInventario, estado) VALUES
    (1, N'LIB-001-01', N'Prestado'),
    (1, N'LIB-001-02', N'Disponible'),
    (1, N'LIB-001-03', N'Disponible'),
    (2, N'LIB-002-01', N'Disponible'),
    (2, N'LIB-002-02', N'Disponible'),
    (3, N'MD-001-01', N'Disponible'),
    (3, N'MD-001-02', N'Danado'),
    (4, N'MD-002-01', N'Disponible');
-- Solicitud
INSERT INTO Solicitud (idPersonaSolicitante, idRecurso, idPersonalAtiende, cantidadSolicitada, cantidadAprobada, tipoPrestamo, fechaSolicitud, fechaInicioUso, fechaFinSolicitada, estado, motivoRechazo) VALUES
    (3, 3, 6, 2, 2, N'Aula', N'2026-11-24 15:00:00', N'2026-11-25 08:00:00', N'2026-11-25 12:00:00', N'Aprobada', NULL),
    (8, 1, 6, 1, 1, N'Domicilio', N'2026-11-20 10:00:00', N'2026-11-20 10:30:00', N'2026-11-27 10:30:00', N'Aprobada', NULL),
    (4, 4, NULL, 1, NULL, N'Aula', N'2026-12-03 07:50:00', N'2026-12-04 09:15:00', N'2026-12-04 10:45:00', N'Pendiente', NULL),
    (9, 2, 6, 1, NULL, N'Domicilio', N'2026-12-01 11:00:00', N'2026-12-01 11:30:00', N'2026-12-08 11:30:00', N'Rechazada', N'Tiene una restricción vigente por retraso');
-- Prestamo
INSERT INTO Prestamo (idSolicitud, idPersonaPrestatario, idPersonalEntrega, fechaPrestamo, fechaDevolucionPrevista, fechaCierre, estado, observaciones) VALUES
    (1, 3, 6, N'2026-11-25 08:00:00', N'2026-11-25 12:00:00', N'2026-11-25 12:30:00', N'Devuelto', NULL),
    (2, 8, 6, N'2026-11-20 10:30:00', N'2026-11-27 10:30:00', NULL, N'Vencido', NULL);
-- DetallePrestamo
INSERT INTO DetallePrestamo (idPrestamo, idEjemplar) VALUES
    (1, 6),
    (1, 7),
    (2, 1);
-- Devolucion
INSERT INTO Devolucion (idPrestamo, idPersonalRecibe, fechaDevolucion, observaciones) VALUES
    (1, 6, N'2026-11-25 12:30:00', N'Un microscopio volvió con el lente rayado');
-- DetalleDevolucion
INSERT INTO DetalleDevolucion (idDevolucion, idDetallePrestamo, resultado, observaciones) VALUES
    (1, 1, N'Bueno', NULL),
    (1, 2, N'Danado', N'Lente objetivo rayado');
-- Multa
INSERT INTO Multa (nombre, causa, tipoRestriccion, duracionDias, vigenteDesde, activa) VALUES
    (N'Retraso en la devolución', N'Retraso', N'SuspensionPrestamo', 7, N'2026-01-01 00:00:00', 1),
    (N'Daño de recurso', N'Dano', N'ReposicionObligatoria', NULL, N'2026-01-01 00:00:00', 1),
    (N'Pérdida de recurso', N'Perdida', N'ReposicionObligatoria', NULL, N'2026-01-01 00:00:00', 1);
-- Restriccion
INSERT INTO Restriccion (idPersona, idMulta, idDetalleDevolucion, motivoAplicado, tipoRestriccion, fechaInicio, fechaFin, estado) VALUES
    (3, 2, 2, N'Lente rayado del microscopio MD-001-02', N'ReposicionObligatoria', N'2026-11-25 12:30:00', NULL, N'Vigente'),
    (9, 1, NULL, N'Devolvió con 3 días de retraso un préstamo anterior', N'SuspensionPrestamo', N'2026-11-28 08:00:00', N'2026-12-05 08:00:00', N'Vigente');
GO

/* ==========================================================================
   10. CONSULTAS DE PRUEBA
   ========================================================================== */
-- SELECT * FROM vw_EstudiantesInscritos WHERE anio = 2026 ORDER BY curso, paralelo, apellidos;
-- SELECT * FROM vw_CuposParalelo WHERE anio = 2026;
-- SELECT * FROM vw_MallaCurricular;
-- SELECT * FROM vw_PromedioMateriaPeriodo;
-- SELECT * FROM vw_AsistenciaMensual;
-- SELECT * FROM vw_RecursoDisponibilidad;
-- SELECT * FROM vw_HistorialPrestamos;
-- EXEC sp_AnularInscripcion @idInscripcion = 4, @motivo = N'Prueba', @idUsuario = 1;  -- falla: clases ya iniciaron
-- EXEC sp_RegistrarRetiro @idInscripcion = 3, @tipo = N'Retiro', @motivo = N'Prueba', @idUsuario = 1;
