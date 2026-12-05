-- Alternativa manual: ejecutar en SQL Server Management Studio o sqlcmd.
-- La aplicación también puede crear estas tablas automáticamente.
IF DB_ID(N'PanitasMallaFabrizioDB') IS NULL
    CREATE DATABASE PanitasMallaFabrizioDB;
GO
USE PanitasMallaFabrizioDB;
GO
-- Ejecutar sobre la base de demostración vacía, no sobre la BD del grupo.
IF OBJECT_ID(N'dbo.Materia', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Materia (
        IdMateria int IDENTITY PRIMARY KEY,
        Nombre nvarchar(100) NOT NULL,
        Descripcion nvarchar(300) NOT NULL,
        Estado bit NOT NULL
    );
    CREATE TABLE dbo.Curso (
        IdCurso int IDENTITY PRIMARY KEY,
        Nombre nvarchar(80) NOT NULL,
        Nivel nvarchar(60) NOT NULL
    );
    CREATE TABLE dbo.Paralelo (
        IdParalelo int IDENTITY PRIMARY KEY,
        Nombre nvarchar(30) NOT NULL,
        Ciclo nvarchar(60) NOT NULL
    );
    CREATE TABLE dbo.GestionAcademica (
        IdGestion int IDENTITY PRIMARY KEY,
        Anio int NOT NULL UNIQUE,
        Estado bit NOT NULL
    );
    CREATE TABLE dbo.MallaCurricular (
        IdMalla int IDENTITY PRIMARY KEY,
        IdGestion int NOT NULL REFERENCES dbo.GestionAcademica(IdGestion),
        IdCurso int NOT NULL REFERENCES dbo.Curso(IdCurso),
        IdParalelo int NOT NULL REFERENCES dbo.Paralelo(IdParalelo),
        Estado bit NOT NULL,
        CONSTRAINT UQ_Malla UNIQUE (IdGestion, IdCurso, IdParalelo)
    );
    CREATE TABLE dbo.AsignacionMateria (
        IdAsignacion int IDENTITY PRIMARY KEY,
        IdMalla int NOT NULL REFERENCES dbo.MallaCurricular(IdMalla),
        IdMateria int NOT NULL REFERENCES dbo.Materia(IdMateria),
        FechaAsignacion datetime2 NOT NULL,
        Estado bit NOT NULL,
        CONSTRAINT UQ_Asignacion UNIQUE (IdMalla, IdMateria)
    );
    CREATE INDEX IX_Malla_IdCurso ON dbo.MallaCurricular(IdCurso);
    CREATE INDEX IX_Malla_IdParalelo ON dbo.MallaCurricular(IdParalelo);
    CREATE INDEX IX_Asignacion_IdMateria ON dbo.AsignacionMateria(IdMateria);
END;
GO
-- El programa inserta los datos de demostración al ejecutarse por primera vez.
