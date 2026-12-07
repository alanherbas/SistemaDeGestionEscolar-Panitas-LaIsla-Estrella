USE GestionEscolar3Grupos;
GO
SELECT * FROM dbo.Materia;
SELECT * FROM dbo.Curso;
SELECT * FROM dbo.Paralelo;
SELECT * FROM dbo.GestionAcademica;
SELECT * FROM dbo.MallaCurricular;
SELECT * FROM dbo.DetalleMalla;
GO
-- Consulta de materias asignadas a la gestión, curso y paralelo.
SELECT g.Anio, c.Nombre AS Curso, p.letra AS Paralelo, t.nombre AS Turno,
       mat.Nombre AS Materia, a.horasSemanales, a.FechaAsignacion, a.activo
FROM dbo.MallaCurricular m
JOIN dbo.GestionAcademica g ON g.IdGestion = m.IdGestion
JOIN dbo.Paralelo p ON p.IdParalelo = m.IdParalelo
JOIN dbo.Curso c ON c.IdCurso = p.IdCurso
JOIN dbo.Turno t ON t.idTurno = p.idTurno
JOIN dbo.DetalleMalla a ON a.IdMalla = m.IdMalla
JOIN dbo.Materia mat ON mat.IdMateria = a.IdMateria
WHERE m.estado <> N'Cerrada' AND a.activo = 1
ORDER BY g.Anio, c.Nombre, p.letra, t.nombre, mat.Nombre;
