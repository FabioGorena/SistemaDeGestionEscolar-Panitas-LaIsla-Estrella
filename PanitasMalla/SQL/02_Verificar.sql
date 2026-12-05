USE PanitasMallaFabrizioDB;
GO
SELECT * FROM dbo.Materia;
SELECT * FROM dbo.Curso;
SELECT * FROM dbo.Paralelo;
SELECT * FROM dbo.GestionAcademica;
SELECT * FROM dbo.MallaCurricular;
SELECT * FROM dbo.AsignacionMateria;
GO
-- Consulta de materias asignadas a la gestión, curso y paralelo.
SELECT g.Anio, c.Nombre AS Curso, p.Nombre AS Paralelo,
       mat.Nombre AS Materia, a.FechaAsignacion, a.Estado
FROM dbo.MallaCurricular m
JOIN dbo.GestionAcademica g ON g.IdGestion = m.IdGestion
JOIN dbo.Curso c ON c.IdCurso = m.IdCurso
JOIN dbo.Paralelo p ON p.IdParalelo = m.IdParalelo
JOIN dbo.AsignacionMateria a ON a.IdMalla = m.IdMalla
JOIN dbo.Materia mat ON mat.IdMateria = a.IdMateria
WHERE m.Estado = 1 AND a.Estado = 1
ORDER BY g.Anio, c.Nombre, p.Nombre, mat.Nombre;
