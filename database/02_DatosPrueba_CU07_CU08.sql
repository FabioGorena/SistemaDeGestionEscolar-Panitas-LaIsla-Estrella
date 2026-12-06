/* ==========================================================================
   DATOS DE PRUEBA · PANITAS CU07 (Anular inscripción) y CU08 (Registrar retiro)
   Autor: Rodolfo Jiménez
   Ejecutar DESPUÉS de 01_GestionEscolar_3Grupos_SQLServer.sql.
   Es idempotente: se puede ejecutar varias veces sin duplicar registros.

   Por qué hace falta:
   · Las inscripciones del script base son de la gestión 2026, cuyas clases
     iniciaron el 02/02/2026: ninguna se puede anular (CU07, extensión 6.a).
   · Este script agrega inscripciones de la gestión 2027 (clases desde el
     01/02/2027) para poder probar la anulación, y más historial de
     comportamiento para comprobar que CU08 lo elimina al registrar el retiro.
   ========================================================================== */
USE GestionEscolar3Grupos;
GO
SET NOCOUNT ON;

-- Estudiantes nuevos (postulantes para la gestión 2027)
IF NOT EXISTS (SELECT 1 FROM Persona WHERE ci = N'14567801')
    INSERT INTO Persona (ci, nombres, apellidos, fechaNacimiento, sexo, direccion)
    VALUES (N'14567801', N'Valeria', N'Quispe Flores', N'2014-04-09', N'F', N'B. Plan 3000');
IF NOT EXISTS (SELECT 1 FROM Persona WHERE ci = N'14567802')
    INSERT INTO Persona (ci, nombres, apellidos, fechaNacimiento, sexo, direccion)
    VALUES (N'14567802', N'Joaquín', N'Mamani Rivero', N'2014-07-17', N'M', N'B. Villa 1ro de Mayo');
IF NOT EXISTS (SELECT 1 FROM Persona WHERE ci = N'14567803')
    INSERT INTO Persona (ci, nombres, apellidos, fechaNacimiento, sexo, direccion)
    VALUES (N'14567803', N'Lucía', N'Saavedra Paz', N'2014-01-28', N'F', N'B. Equipetrol Norte');

INSERT INTO Estudiante (idPersona, codigoRude, fechaIngreso, estado)
SELECT p.idPersona, v.rude, N'2026-11-20', N'Activo'
FROM (VALUES (N'14567801', N'RUDE-80101'), (N'14567802', N'RUDE-80102'), (N'14567803', N'RUDE-80103')) v(ci, rude)
JOIN Persona p ON p.ci = v.ci
WHERE NOT EXISTS (SELECT 1 FROM Estudiante e WHERE e.idPersona = p.idPersona);

-- Inscripciones de la gestión 2027 (anulables: las clases aún no iniciaron)
DECLARE @g2027 INT = (SELECT idGestion FROM GestionAcademica WHERE anio = 2027);

INSERT INTO Inscripcion (idEstudiante, idParalelo, idGestion, idUsuarioRegistro, fechaInscripcion, estado, pagoInicial, documentacionCompleta)
SELECT p.idPersona, v.idParalelo, @g2027, 7, v.fecha, v.estado, v.pago, v.doc
FROM (VALUES
        (N'14567801', 1, N'2026-11-25 09:10:00', N'Activa',    350.0, 1),
        (N'14567802', 3, N'2026-11-26 10:30:00', N'Pendiente',   0.0, 0),
        (N'14567803', 4, N'2026-11-28 11:45:00', N'Activa',    350.0, 1),
        (N'13456781', 3, N'2026-12-01 08:20:00', N'Activa',    350.0, 1)   -- Valentina: promoción a 2do de Secundaria
     ) v(ci, idParalelo, fecha, estado, pago, doc)
JOIN Persona p ON p.ci = v.ci
WHERE @g2027 IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM Inscripcion i WHERE i.idEstudiante = p.idPersona AND i.idGestion = @g2027);

-- Más historial de comportamiento (gestión 2026) para probar CU08
IF NOT EXISTS (SELECT 1 FROM Comportamiento WHERE idEstudiante = 11)
    INSERT INTO Comportamiento (idEstudiante, fecha, descripcion) VALUES
        (11, N'2026-08-19 09:30:00', N'Uso del celular durante la clase de Matemática.'),
        (11, N'2026-10-02 11:15:00', N'Salió del aula sin autorización.');
GO

-- Verificación rápida
SELECT i.idInscripcion, g.anio, p.apellidos + N', ' + p.nombres AS estudiante, i.estado,
       g.fechaInicioClases,
       CASE WHEN CAST(GETDATE() AS DATE) < g.fechaInicioClases THEN N'Sí' ELSE N'No' END AS anulable
FROM Inscripcion i
JOIN GestionAcademica g ON g.idGestion = i.idGestion
JOIN Persona p ON p.idPersona = i.idEstudiante
ORDER BY g.anio, i.idInscripcion;
GO
