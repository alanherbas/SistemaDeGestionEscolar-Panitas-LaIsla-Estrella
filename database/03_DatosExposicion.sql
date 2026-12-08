/* ==========================================================================
   DATOS PARA LA EXPOSICIÓN · integración de los 3 grupos
   Ejecutar DESPUÉS de 01_GestionEscolar_3Grupos_SQLServer.sql
   (y de 02_DatosPrueba_CU07_CU08.sql, que es opcional).

   Llena la gestión 2026 como si el año escolar estuviera por terminar:
   · Panitas : más materias, cursos y paralelos, mallas, 38 estudiantes con
               sus tutores, inscripciones 2026 (activas, pendiente, retiro y
               traslado) e inscripciones 2027 que todavía se pueden anular.
   · La Isla : 5 docentes nuevos y un subdirector, asignaciones y horario de
               lunes a viernes, notas de los 3 trimestres, tareas con entregas,
               asistencia de noviembre y diciembre, justificaciones y
               solicitudes de autorización.
   · Estrella: 15 recursos nuevos con sus ejemplares, préstamos de agosto a
               diciembre (devueltos, en curso y vencidos), solicitudes
               pendientes, aprobadas y rechazadas, multas y alertas.

   Se ejecuta una sola vez: si los datos ya están, no hace nada.
   Todo va en una transacción: si algo falla, no queda nada a medias.
   Las notas y la asistencia se calculan con CHECKSUM, así que salen
   iguales en cada computadora.
   ========================================================================== */
USE GestionEscolar3Grupos;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM Persona WHERE ci = N'4823156')
BEGIN
    PRINT N'Los datos de la exposición ya están cargados; no se cambió nada.';
    RETURN;
END

DECLARE @g2026 INT = (SELECT idGestion FROM GestionAcademica WHERE anio = 2026);
DECLARE @g2027 INT = (SELECT idGestion FROM GestionAcademica WHERE anio = 2027);
IF @g2026 IS NULL OR @g2027 IS NULL
    THROW 50100, N'Faltan las gestiones 2026 y 2027: ejecute primero el script 01.', 1;

BEGIN TRANSACTION;

/* --------------------------------------------------------------------------
   1. Personal nuevo (subdirector y docentes) con sus usuarios
   -------------------------------------------------------------------------- */
DECLARE @staff TABLE (ci NVARCHAR(20), nombres NVARCHAR(80), apellidos NVARCHAR(80), nac DATE, sexo CHAR(1),
    tel NVARCHAR(20), correo NVARCHAR(120), dir NVARCHAR(200), cod NVARCHAR(20), tipo NVARCHAR(20),
    especialidad NVARCHAR(100), usuario NVARCHAR(50), rol NVARCHAR(50));
INSERT INTO @staff VALUES
    (N'4823156', N'Fernando', N'Castro Justiniano', '1972-10-05', 'M', N'71122334', N'subdireccion@colegio.edu.bo', N'Av. San Martín 450', N'EMP-008', N'Directivo', NULL, N'fcastro', N'Subdirector'),
    (N'6512347', N'Gabriela', N'Montaño Rivero', '1987-03-18', 'F', N'72233445', N'gmontano@colegio.edu.bo', N'C. Libertad 88', N'EMP-009', N'Docente', N'Inglés', N'gmontano', N'Docente'),
    (N'5934721', N'Óscar', N'Salvatierra Peña', '1983-08-02', 'M', N'73344556', N'osalvatierra@colegio.edu.bo', N'Av. Piraí 1020', N'EMP-010', N'Docente', N'Educación Física', N'osalvatierra', N'Docente'),
    (N'6871234', N'Verónica', N'Áñez Callaú', '1989-12-11', 'F', N'74455667', N'vanez@colegio.edu.bo', N'C. Warnes 312', N'EMP-011', N'Docente', N'Ciencias Sociales', N'vanez', N'Docente'),
    (N'5487123', N'Hugo', N'Choque Mamani', '1981-05-27', 'M', N'75566778', N'hchoque@colegio.edu.bo', N'B. Villa Busch', N'EMP-012', N'Docente', N'Física y Química', N'hchoque', N'Docente');

INSERT INTO Persona (ci, nombres, apellidos, fechaNacimiento, sexo, telefono, correo, direccion)
SELECT ci, nombres, apellidos, nac, sexo, tel, correo, dir FROM @staff;

INSERT INTO Personal (idPersona, codigoEmpleado, tipoPersonal, estado)
SELECT p.idPersona, s.cod, s.tipo, N'Activo' FROM @staff s JOIN Persona p ON p.ci = s.ci;

INSERT INTO Docente (idPersona, especialidad)
SELECT p.idPersona, s.especialidad FROM @staff s JOIN Persona p ON p.ci = s.ci WHERE s.tipo = N'Docente';

INSERT INTO Usuario (idPersona, idRol, nombreUsuario, contrasenaHash, estado)
SELECT p.idPersona, r.idRol, s.usuario, N'HASH_SIMULADO', N'Activo'
FROM @staff s JOIN Persona p ON p.ci = s.ci JOIN Rol r ON r.nombre = s.rol;

/* --------------------------------------------------------------------------
   2. Espacios, áreas, materias, cursos y paralelos (Panitas CU01-CU02)
   -------------------------------------------------------------------------- */
INSERT INTO Espacio (nombre, capacidad)
SELECT v.nombre, v.capacidad
FROM (VALUES (N'Aula 103', 35), (N'Aula 104', 35), (N'Sala de Computación', 30), (N'Cancha polifuncional', 60)) v(nombre, capacidad)
WHERE NOT EXISTS (SELECT 1 FROM Espacio e WHERE e.nombre = v.nombre);

INSERT INTO AreaAcademica (nombre, descripcion)
SELECT v.nombre, v.descripcion
FROM (VALUES (N'Artes y Educación Física', N'Artes plásticas, música y deporte'),
             (N'Técnica Tecnológica', N'Técnica general y computación')) v(nombre, descripcion)
WHERE NOT EXISTS (SELECT 1 FROM AreaAcademica a WHERE a.nombre = v.nombre);

INSERT INTO Materia (idAreaAcademica, codigo, nombre, descripcion, cargaHorariaSemanal, activo)
SELECT a.idAreaAcademica, v.codigo, v.nombre, v.descripcion, v.horas, v.activo
FROM (VALUES
        (N'Comunicación y Lenguajes', N'ING-101', N'Inglés', N'Lengua extranjera: comprensión y expresión', 3, 1),
        (N'Artes y Educación Física', N'EFD-101', N'Educación Física y Deportes', N'Condición física, vóleibol y básquetbol', 3, 1),
        (N'Ciencias Naturales', N'FIS-101', N'Física', N'Cinemática y dinámica básica', 3, 1),
        (N'Ciencias Naturales', N'QMC-101', N'Química', N'Materia, mezclas y tabla periódica', 3, 1),
        (N'Artes y Educación Física', N'ART-101', N'Artes Plásticas y Visuales', N'Dibujo, color y composición', 2, 1),
        (N'Artes y Educación Física', N'MUS-101', N'Educación Musical', N'Lectura musical y práctica coral', 2, 1),
        (N'Técnica Tecnológica', N'TEC-101', N'Técnica Tecnológica General', N'Proyectos productivos escolares', 2, 1),
        (N'Ciencias Sociales', N'VAL-101', N'Valores, Espiritualidades y Religiones', N'Convivencia y valores', 2, 1),
        (N'Técnica Tecnológica', N'CMP-101', N'Computación', N'Ofimática y pensamiento computacional', 2, 1),
        (N'Técnica Tecnológica', N'TVO-099', N'Técnica Vocacional (plan anterior)', N'Reemplazada por Técnica Tecnológica General', 2, 0)
     ) v(area, codigo, nombre, descripcion, horas, activo)
JOIN AreaAcademica a ON a.nombre = v.area
WHERE NOT EXISTS (SELECT 1 FROM Materia m WHERE m.codigo = v.codigo);

INSERT INTO Curso (nivel, grado, nombre, activo)
SELECT v.nivel, v.grado, v.nombre, 1
FROM (VALUES (N'Secundaria', 3, N'3ro de Secundaria'), (N'Primaria', 5, N'5to de Primaria')) v(nivel, grado, nombre)
WHERE NOT EXISTS (SELECT 1 FROM Curso c WHERE c.nivel = v.nivel AND c.grado = v.grado);

INSERT INTO Paralelo (idCurso, idTurno, letra, cupoMaximo, activo)
SELECT c.idCurso, t.idTurno, v.letra, v.cupo, 1
FROM (VALUES (N'Secundaria', 2, N'Manana', N'B', 30), (N'Secundaria', 3, N'Manana', N'A', 30), (N'Primaria', 5, N'Tarde', N'A', 25)) v(nivel, grado, turno, letra, cupo)
JOIN Curso c ON c.nivel = v.nivel AND c.grado = v.grado
JOIN Turno t ON t.nombre = v.turno
WHERE NOT EXISTS (SELECT 1 FROM Paralelo p WHERE p.idCurso = c.idCurso AND p.idTurno = t.idTurno AND p.letra = v.letra);

-- Claves cortas de los paralelos que usa el resto del script
DECLARE @par TABLE (clave NVARCHAR(5) PRIMARY KEY, idParalelo INT);
INSERT INTO @par (clave, idParalelo)
SELECT v.clave, p.idParalelo
FROM (VALUES (N'p1A', N'Secundaria', 1, N'A'), (N'p1B', N'Secundaria', 1, N'B'), (N'p2A', N'Secundaria', 2, N'A'),
             (N'p2B', N'Secundaria', 2, N'B'), (N'p3A', N'Secundaria', 3, N'A'), (N'p6A', N'Primaria', 6, N'A'),
             (N'p5A', N'Primaria', 5, N'A')) v(clave, nivel, grado, letra)
JOIN Curso c ON c.nivel = v.nivel AND c.grado = v.grado
JOIN Paralelo p ON p.idCurso = c.idCurso AND p.letra = v.letra;
IF (SELECT COUNT(*) FROM @par) <> 7
    THROW 50101, N'No se encontraron los paralelos esperados del script 01.', 1;

/* --------------------------------------------------------------------------
   3. Mallas curriculares 2026 (Panitas CU03-CU04)
   -------------------------------------------------------------------------- */
INSERT INTO MallaCurricular (idGestion, idParalelo, estado)
SELECT @g2026, p.idParalelo, N'Vigente' FROM @par p
WHERE p.clave = N'p6A' AND NOT EXISTS (SELECT 1 FROM MallaCurricular m WHERE m.idGestion = @g2026 AND m.idParalelo = p.idParalelo);

INSERT INTO DetalleMalla (idMalla, idMateria, horasSemanales, fechaAsignacion, activo)
SELECT m.idMalla, ma.idMateria, ma.cargaHorariaSemanal, '2026-01-21', 1
FROM (VALUES
        (N'p1A', N'ING-101'), (N'p1A', N'EFD-101'), (N'p1A', N'ART-101'), (N'p1A', N'TEC-101'), (N'p1A', N'VAL-101'),
        (N'p1B', N'SOC-101'), (N'p1B', N'ING-101'), (N'p1B', N'EFD-101'), (N'p1B', N'CMP-101'),
        (N'p2A', N'CNT-101'), (N'p2A', N'SOC-101'), (N'p2A', N'FIS-101'), (N'p2A', N'QMC-101'), (N'p2A', N'ING-101'),
        (N'p6A', N'MAT-101'), (N'p6A', N'LEN-101'), (N'p6A', N'CNT-101'), (N'p6A', N'SOC-101'),
        (N'p6A', N'ING-101'), (N'p6A', N'EFD-101'), (N'p6A', N'ART-101'), (N'p6A', N'MUS-101')
     ) v(clave, codigo)
JOIN @par p ON p.clave = v.clave
JOIN MallaCurricular m ON m.idParalelo = p.idParalelo AND m.idGestion = @g2026
JOIN Materia ma ON ma.codigo = v.codigo
WHERE NOT EXISTS (SELECT 1 FROM DetalleMalla d WHERE d.idMalla = m.idMalla AND d.idMateria = ma.idMateria);

/* --------------------------------------------------------------------------
   4. Estudiantes y tutores
   -------------------------------------------------------------------------- */
DECLARE @barrio TABLE (n INT PRIMARY KEY, nombre NVARCHAR(60));
INSERT INTO @barrio VALUES (0, N'B. Equipetrol'), (1, N'B. Hamacas'), (2, N'B. Urbarí'), (3, N'B. Las Palmas'),
    (4, N'B. Sirari'), (5, N'B. Plan 3000'), (6, N'B. Villa 1ro de Mayo'), (7, N'B. Barrio Lindo'),
    (8, N'B. El Trompillo'), (9, N'B. Los Mangales'), (10, N'B. Cristo Rey'), (11, N'B. La Cuchilla');

DECLARE @est TABLE (n INT PRIMARY KEY, ci NVARCHAR(20), nombres NVARCHAR(80), apellidos NVARCHAR(80), nac DATE, sexo CHAR(1),
    par NVARCHAR(5), estado NVARCHAR(20), tCi NVARCHAR(20), tNombres NVARCHAR(80), tApellidos NVARCHAR(80),
    parentesco NVARCHAR(30), ocupacion NVARCHAR(80));
INSERT INTO @est VALUES
    -- 1ro de Secundaria A (mañana)
    (1,  N'13457001', N'Andrea', N'Gutiérrez Saucedo', '2013-02-11', 'F', N'p1A', N'Activa', N'3457101', N'Marcelo', N'Gutiérrez Rivero', N'Padre', N'Abogado'),
    (2,  N'13457002', N'Thiago', N'Justiniano Vaca', '2013-06-23', 'M', N'p1A', N'Activa', N'3457102', N'Lorena', N'Vaca Suárez', N'Madre', N'Profesora'),
    (3,  N'13457003', N'Isabella', N'Moreno Antelo', '2013-09-05', 'F', N'p1A', N'Activa', N'3457103', N'Carla', N'Antelo Ribera', N'Madre', N'Arquitecta'),
    (4,  N'13457004', N'Nicolás', N'Céspedes Rojas', '2013-01-30', 'M', N'p1A', N'Activa', N'3457104', N'Hernán', N'Céspedes Lima', N'Padre', N'Mecánico'),
    (5,  N'13457005', N'Mariana', N'Flores Égüez', '2013-11-14', 'F', N'p1A', N'Activa', N'3457105', N'Silvia', N'Égüez Paz', N'Madre', N'Comerciante'),
    (6,  N'13457006', N'Santiago', N'Ribera Melgar', '2013-04-08', 'M', N'p1A', N'Activa', N'3457106', N'Javier', N'Ribera Soria', N'Padre', N'Agrónomo'),
    (7,  N'13457007', N'Daniela', N'Vargas Chávez', '2013-07-19', 'F', N'p1A', N'Activa', N'3457107', N'Patricia', N'Chávez Rocha', N'Madre', N'Enfermera'),
    (8,  N'13457008', N'Adrián', N'Salazar Cuéllar', '2013-03-27', 'M', N'p1A', N'Activa', N'3457108', N'Roberto', N'Salazar Montero', N'Padre', N'Contador'),
    (9,  N'13457009', N'Valeria', N'Arteaga Roca', '2013-12-02', 'F', N'p1A', N'Activa', N'3457109', N'Mónica', N'Roca Arias', N'Madre', N'Odontóloga'),
    -- 1ro de Secundaria B (mañana)
    (10, N'13457010', N'Emiliano', N'Soliz Pinto', '2013-05-16', 'M', N'p1B', N'Activa', N'3457110', N'Ana', N'Pinto Coronado', N'Madre', N'Secretaria'),
    (11, N'13457011', N'Renata', N'Durán Hurtado', '2013-08-29', 'F', N'p1B', N'Activa', N'3457111', N'Luis', N'Durán Medina', N'Padre', N'Ingeniero de sistemas'),
    (12, N'13457012', N'Joaquín', N'Peña Aguilera', '2013-10-03', 'M', N'p1B', N'Activa', N'3457112', N'Gabriela', N'Aguilera Rojas', N'Madre', N'Psicóloga'),
    (13, N'13457013', N'Antonella', N'Rivero Zabala', '2013-02-21', 'F', N'p1B', N'Activa', N'3457113', N'Fernando', N'Rivero Cortez', N'Padre', N'Transportista'),
    (14, N'13457014', N'Benjamín', N'Mercado Ortiz', '2013-06-07', 'M', N'p1B', N'Activa', N'3457114', N'Claudia', N'Ortiz Banegas', N'Madre', N'Comerciante'),
    (15, N'13457015', N'Luciana', N'Toledo Parada', '2013-09-12', 'F', N'p1B', N'Activa', N'3457115', N'Marco', N'Toledo Vásquez', N'Padre', N'Médico'),
    (16, N'13457016', N'Matías', N'Áñez Rosales', '2013-01-17', 'M', N'p1B', N'Activa', N'3457116', N'Rocío', N'Rosales Terrazas', N'Madre', N'Profesora'),
    (17, N'13457017', N'Paula', N'Cabrera Villarroel', '2013-04-25', 'F', N'p1B', N'Retirada', N'3457117', N'Jorge', N'Cabrera Molina', N'Padre', N'Policía'),
    (18, N'13457018', N'Gabriel', N'Bustos Herrera', '2013-11-30', 'M', N'p1B', N'Activa', N'3457118', N'Verónica', N'Herrera Salvatierra', N'Madre', N'Cajera'),
    (19, N'13457019', N'Ximena', N'Lijerón Sosa', '2013-07-03', 'F', N'p1B', N'Pendiente', N'3457119', N'Eduardo', N'Lijerón Arce', N'Padre', N'Carpintero'),
    -- 2do de Secundaria A (mañana)
    (20, N'13457020', N'Alejandro', N'Gutiérrez Saucedo', '2012-03-09', 'M', N'p2A', N'Activa', N'3457101', N'Marcelo', N'Gutiérrez Rivero', N'Padre', N'Abogado'),
    (21, N'13457021', N'Fernanda', N'Montenegro Vaca', '2012-05-22', 'F', N'p2A', N'Activa', N'3457120', N'Wilson', N'Montenegro Rueda', N'Padre', N'Ganadero'),
    (22, N'13457022', N'Rodrigo', N'Suárez Peredo', '2012-08-14', 'M', N'p2A', N'Activa', N'3457121', N'Teresa', N'Peredo Mendoza', N'Madre', N'Abogada'),
    (23, N'13457023', N'Micaela', N'Ortiz Salvatierra', '2012-10-30', 'F', N'p2A', N'Activa', N'3457122', N'Raúl', N'Ortiz Rojas', N'Padre', N'Electricista'),
    (24, N'13457024', N'Lucas', N'Pedraza Chávez', '2012-01-11', 'M', N'p2A', N'Activa', N'3457123', N'Sandra', N'Chávez Barba', N'Madre', N'Farmacéutica'),
    (25, N'13457025', N'Camila', N'Rojas Ardaya', '2012-06-18', 'F', N'p2A', N'Activa', N'3457124', N'Miguel', N'Rojas Gil', N'Padre', N'Comerciante'),
    (26, N'13457026', N'Esteban', N'Landívar Ruiz', '2012-12-05', 'M', N'p2A', N'Retirada', N'3457125', N'Mirtha', N'Ruiz Céspedes', N'Madre', N'Profesora'),
    (27, N'13457027', N'Abigail', N'Mendoza Quiroga', '2012-09-26', 'F', N'p2A', N'Activa', N'3457126', N'Pablo', N'Mendoza Aliaga', N'Padre', N'Chofer'),
    (28, N'13457028', N'Sebastián', N'Ibáñez Gil', '2012-04-02', 'M', N'p2A', N'Activa', N'3457127', N'Natalia', N'Gil Prado', N'Madre', N'Administradora'),
    (29, N'13457029', N'Valentina', N'Chávez Rivera', '2012-07-15', 'F', N'p2A', N'Activa', N'3457128', N'Germán', N'Chávez Ardaya', N'Padre', N'Mecánico'),
    -- 6to de Primaria A (tarde)
    (30, N'13457030', N'Tomás', N'Justiniano Vaca', '2014-02-14', 'M', N'p6A', N'Activa', N'3457102', N'Lorena', N'Vaca Suárez', N'Madre', N'Profesora'),
    (31, N'13457031', N'Sara', N'Coimbra Rivero', '2014-05-09', 'F', N'p6A', N'Activa', N'3457129', N'Julia', N'Rivero Peña', N'Madre', N'Costurera'),
    (32, N'13457032', N'Martín', N'Saucedo Hurtado', '2014-08-21', 'M', N'p6A', N'Activa', N'3457130', N'Ernesto', N'Saucedo Rivas', N'Padre', N'Albañil'),
    (33, N'13457033', N'Ana Lucía', N'Rocha Méndez', '2014-03-18', 'F', N'p6A', N'Activa', N'3457131', N'Liliana', N'Méndez Torrico', N'Madre', N'Comerciante'),
    (34, N'13457034', N'Iker', N'Velasco Aguilar', '2014-11-06', 'M', N'p6A', N'Activa', N'3457132', N'Rubén', N'Velasco Pardo', N'Padre', N'Técnico electrónico'),
    (35, N'13457035', N'Florencia', N'Salvatierra Lino', '2014-06-27', 'F', N'p6A', N'Activa', N'3457133', N'Cecilia', N'Lino Ruiz', N'Madre', N'Profesora'),
    (36, N'13457036', N'Bruno', N'Ardaya Justiniano', '2014-01-04', 'M', N'p6A', N'Activa', N'3457134', N'Ramiro', N'Ardaya Soto', N'Padre', N'Ganadero'),
    (37, N'13457037', N'Josefina', N'Paz Zeballos', '2014-09-13', 'F', N'p6A', N'Activa', N'3457135', N'María', N'Zeballos Cruz', N'Madre', N'Enfermera'),
    (38, N'13457038', N'Leonardo', N'Castedo Rojas', '2014-04-29', 'M', N'p6A', N'Activa', N'3457136', N'Daniel', N'Castedo Ibarra', N'Padre', N'Contador');

INSERT INTO Persona (ci, nombres, apellidos, fechaNacimiento, sexo, direccion)
SELECT e.ci, e.nombres, e.apellidos, e.nac, e.sexo, b.nombre
FROM @est e JOIN @barrio b ON b.n = (e.n - 1) % 12;

-- Un tutor por familia: los hermanos (Gutiérrez Saucedo, Justiniano Vaca) comparten tutor
INSERT INTO Persona (ci, nombres, apellidos, sexo, telefono, direccion)
SELECT t.tCi, MIN(t.tNombres), MIN(t.tApellidos), CASE MIN(t.parentesco) WHEN N'Madre' THEN 'F' ELSE 'M' END,
       N'7' + RIGHT(N'0000000' + CAST((CAST(RIGHT(t.tCi, 3) AS INT) * 91373) % 10000000 AS NVARCHAR(10)), 7),
       MIN(b.nombre)
FROM @est t JOIN @barrio b ON b.n = (t.n - 1) % 12
GROUP BY t.tCi;

INSERT INTO Estudiante (idPersona, codigoRude, fechaIngreso, estado)
SELECT p.idPersona, N'RUDE-' + CAST(81000 + e.n AS NVARCHAR(10)),
       CASE e.par WHEN N'p6A' THEN '2021-02-01' WHEN N'p2A' THEN '2019-02-04' ELSE '2020-02-03' END,
       CASE e.n WHEN 17 THEN N'Trasladado' WHEN 26 THEN N'Retirado' ELSE N'Activo' END
FROM @est e JOIN Persona p ON p.ci = e.ci;

INSERT INTO Tutor (idPersona, ocupacion, telefonoAlternativo)
SELECT p.idPersona, MIN(e.ocupacion), NULL
FROM @est e JOIN Persona p ON p.ci = e.tCi
GROUP BY p.idPersona;

INSERT INTO EstudianteTutor (idEstudiante, idTutor, parentesco, esTutorLegal, esContactoPrincipal)
SELECT pe.idPersona, pt.idPersona, e.parentesco, 1, 1
FROM @est e JOIN Persona pe ON pe.ci = e.ci JOIN Persona pt ON pt.ci = e.tCi;

-- Usuarios de demostración: una estudiante y su padre (tutor de dos hermanos)
INSERT INTO Usuario (idPersona, idRol, nombreUsuario, contrasenaHash, estado)
SELECT p.idPersona, r.idRol, v.usuario, N'HASH_SIMULADO', N'Activo'
FROM (VALUES (N'13457001', N'Estudiante', N'agutierrez'), (N'3457101', N'Tutor', N'mgutierrez')) v(ci, rol, usuario)
JOIN Persona p ON p.ci = v.ci JOIN Rol r ON r.nombre = v.rol;

DECLARE @uSecretaria INT = (SELECT idUsuario FROM Usuario WHERE nombreUsuario = N'jmamani');
DECLARE @uDirectora  INT = (SELECT idUsuario FROM Usuario WHERE nombreUsuario = N'mquiroga');

/* --------------------------------------------------------------------------
   5. Inscripciones 2026 y 2027 con constancias y auditoría (Panitas CU05-CU09)
   -------------------------------------------------------------------------- */
DECLARE @insNuevas TABLE (idInscripcion INT PRIMARY KEY, idEstudiante INT, idParalelo INT, idGestion INT,
                          fecha DATETIME2(0), idUsuario INT);

INSERT INTO Inscripcion (idEstudiante, idParalelo, idGestion, idUsuarioRegistro, fechaInscripcion, estado, pagoInicial, documentacionCompleta)
OUTPUT inserted.idInscripcion, inserted.idEstudiante, inserted.idParalelo, inserted.idGestion, inserted.fechaInscripcion, inserted.idUsuarioRegistro
INTO @insNuevas
SELECT p.idPersona, pa.idParalelo, @g2026, @uSecretaria,
       DATEADD(MINUTE, (e.n % 8) * 25, DATEADD(DAY, e.n % 10, CAST('2026-01-19T08:30:00' AS DATETIME2(0)))),
       e.estado,
       CASE WHEN e.estado = N'Pendiente' THEN 0 ELSE 350 END,
       CASE WHEN e.estado = N'Pendiente' OR e.n IN (8, 24, 36) THEN 0 ELSE 1 END
FROM @est e JOIN Persona p ON p.ci = e.ci JOIN @par pa ON pa.clave = e.par;

-- 2027: promociones ya registradas (las clases empiezan el 01/02/2027: se pueden anular, CU07)
INSERT INTO Inscripcion (idEstudiante, idParalelo, idGestion, idUsuarioRegistro, fechaInscripcion, estado, pagoInicial, documentacionCompleta)
OUTPUT inserted.idInscripcion, inserted.idEstudiante, inserted.idParalelo, inserted.idGestion, inserted.fechaInscripcion, inserted.idUsuarioRegistro
INTO @insNuevas
SELECT p.idPersona, pa.idParalelo, @g2027, @uSecretaria, v.fecha, v.estado,
       CASE WHEN v.estado = N'Pendiente' THEN 0 ELSE 350 END,
       CASE WHEN v.estado = N'Pendiente' THEN 0 ELSE 1 END
FROM (VALUES
        (N'13457001', N'p2A', CAST('2026-11-16T09:00:00' AS DATETIME2(0)), N'Activa'),
        (N'13457002', N'p2A', CAST('2026-11-16T09:20:00' AS DATETIME2(0)), N'Activa'),
        (N'13457003', N'p2A', CAST('2026-11-17T10:10:00' AS DATETIME2(0)), N'Activa'),
        (N'13457004', N'p2A', CAST('2026-11-18T08:45:00' AS DATETIME2(0)), N'Pendiente'),
        (N'13457005', N'p2A', CAST('2026-11-19T11:30:00' AS DATETIME2(0)), N'Activa'),
        (N'13456782', N'p2A', CAST('2026-11-20T09:40:00' AS DATETIME2(0)), N'Activa'),
        (N'13457010', N'p2B', CAST('2026-11-23T08:50:00' AS DATETIME2(0)), N'Activa'),
        (N'13457011', N'p2B', CAST('2026-11-24T09:15:00' AS DATETIME2(0)), N'Activa'),
        (N'13457012', N'p2B', CAST('2026-11-25T10:00:00' AS DATETIME2(0)), N'Activa'),
        (N'13457030', N'p1A', CAST('2026-12-01T14:00:00' AS DATETIME2(0)), N'Activa'),
        (N'13457031', N'p1A', CAST('2026-12-02T14:30:00' AS DATETIME2(0)), N'Activa'),
        (N'13457032', N'p1B', CAST('2026-12-03T15:10:00' AS DATETIME2(0)), N'Pendiente'),
        (N'13457035', N'p1B', CAST('2026-12-04T16:00:00' AS DATETIME2(0)), N'Activa')
     ) v(ci, par, fecha, estado)
JOIN Persona p ON p.ci = v.ci
JOIN @par pa ON pa.clave = v.par
WHERE NOT EXISTS (SELECT 1 FROM Inscripcion i WHERE i.idEstudiante = p.idPersona AND i.idGestion = @g2027
                  AND i.estado IN (N'Pendiente', N'Activa'));

INSERT INTO Constancia (idInscripcion, nroConstancia, tipo, codigoVerificacion, fechaEmision, detalle)
SELECT n.idInscripcion,
       N'INS-' + RIGHT(CAST(YEAR(n.fecha) AS NVARCHAR(4)), 2) + RIGHT(N'0000' + CAST(n.idInscripcion AS NVARCHAR(10)), 4),
       N'Inscripcion', CONVERT(NVARCHAR(40), NEWID()), DATEADD(MINUTE, 5, n.fecha),
       N'Inscripción a ' + c.nombre + N' ' + pa.letra + N' - ' + CASE t.nombre WHEN N'Manana' THEN N'Mañana' ELSE t.nombre END
             + N' (gestión ' + CAST(g.anio AS NVARCHAR(4)) + N')'
FROM @insNuevas n
JOIN Paralelo pa ON pa.idParalelo = n.idParalelo JOIN Curso c ON c.idCurso = pa.idCurso JOIN Turno t ON t.idTurno = pa.idTurno
JOIN GestionAcademica g ON g.idGestion = n.idGestion;

INSERT INTO Auditoria (idUsuario, fechaHora, accion, entidad, idRegistro, campo, valorAnterior, valorNuevo, motivo)
SELECT n.idUsuario, n.fecha, N'Crear', N'Inscripcion', n.idInscripcion, NULL, NULL, NULL,
       N'Inscripcion:' + CAST(n.idInscripcion AS NVARCHAR(10))
FROM @insNuevas n;

-- Un retiro y un traslado durante 2026 (CU08: conservan las notas)
DECLARE @ret TABLE (ci NVARCHAR(20), tipo NVARCHAR(20), fecha DATE, motivo NVARCHAR(300), destino NVARCHAR(150));
INSERT INTO @ret VALUES
    (N'13457026', N'Retiro', '2026-09-15', N'La familia se muda al exterior por motivos de trabajo', NULL),
    (N'13457017', N'Traslado', '2026-10-20', N'Cambio de residencia de la familia a Sucre', N'U.E. Sagrado Corazón - Sucre');

DECLARE @retNuevos TABLE (idRetiro INT, idInscripcion INT);
INSERT INTO Retiro (idInscripcion, idUsuarioRegistro, tipo, fecha, motivo, institucionDestino)
OUTPUT inserted.idRetiro, inserted.idInscripcion INTO @retNuevos
SELECT i.idInscripcion, @uSecretaria, r.tipo, r.fecha, r.motivo, r.destino
FROM @ret r JOIN Persona p ON p.ci = r.ci
JOIN Inscripcion i ON i.idEstudiante = p.idPersona AND i.idGestion = @g2026 AND i.estado = N'Retirada';

INSERT INTO Constancia (idInscripcion, nroConstancia, tipo, codigoVerificacion, fechaEmision, detalle)
SELECT rn.idInscripcion, N'RET-' + RIGHT(N'00000' + CAST(rn.idRetiro AS NVARCHAR(10)), 5), N'Retiro',
       CONVERT(NVARCHAR(40), NEWID()), DATEADD(HOUR, 11, CAST(r.fecha AS DATETIME2(0))),
       N'Constancia de ' + LOWER(r.tipo) + N'. Motivo: ' + r.motivo
FROM @retNuevos rn JOIN Retiro r ON r.idRetiro = rn.idRetiro;

INSERT INTO Auditoria (idUsuario, fechaHora, accion, entidad, idRegistro, campo, valorAnterior, valorNuevo, motivo)
SELECT @uSecretaria, DATEADD(HOUR, 11, CAST(r.fecha AS DATETIME2(0))), N'CambiarEstado', N'Inscripcion', rn.idInscripcion,
       N'estado', N'Activa', N'Retirada', r.motivo
FROM @retNuevos rn JOIN Retiro r ON r.idRetiro = rn.idRetiro;

/* --------------------------------------------------------------------------
   6. Asignaciones docentes y horario (La Isla)
   -------------------------------------------------------------------------- */
DECLARE @asig TABLE (usuario NVARCHAR(50), codigo NVARCHAR(15), clave NVARCHAR(5));
INSERT INTO @asig VALUES
    (N'vanez', N'SOC-101', N'p1A'), (N'gmontano', N'ING-101', N'p1A'), (N'osalvatierra', N'EFD-101', N'p1A'),
    (N'psuarez', N'CNT-101', N'p1B'), (N'vanez', N'SOC-101', N'p1B'), (N'gmontano', N'ING-101', N'p1B'), (N'osalvatierra', N'EFD-101', N'p1B'),
    (N'rgutierrez', N'LEN-101', N'p2A'), (N'vanez', N'SOC-101', N'p2A'), (N'hchoque', N'FIS-101', N'p2A'), (N'gmontano', N'ING-101', N'p2A'),
    (N'lfernandez', N'MAT-101', N'p6A'), (N'rgutierrez', N'LEN-101', N'p6A'), (N'psuarez', N'CNT-101', N'p6A'),
    (N'vanez', N'SOC-101', N'p6A'), (N'gmontano', N'ING-101', N'p6A'), (N'osalvatierra', N'EFD-101', N'p6A');

INSERT INTO AsignacionDocente (idDocente, idMateria, idParalelo, idGestion, fechaInicio, fechaFin, estado)
SELECT u.idPersona, m.idMateria, p.idParalelo, @g2026, '2026-02-02', NULL, N'Vigente'
FROM @asig a JOIN Usuario u ON u.nombreUsuario = a.usuario JOIN Materia m ON m.codigo = a.codigo JOIN @par p ON p.clave = a.clave
WHERE NOT EXISTS (SELECT 1 FROM AsignacionDocente x WHERE x.idMateria = m.idMateria AND x.idParalelo = p.idParalelo
                  AND x.idGestion = @g2026 AND x.estado = N'Vigente');

-- Horario: la profesora Lucía Fernández (lfernandez) tiene clases todos los días hábiles
DECLARE @bloq TABLE (codigo NVARCHAR(15), clave NVARCHAR(5), dia TINYINT, ini TIME(0), fin TIME(0), espacio NVARCHAR(60));
INSERT INTO @bloq VALUES
    (N'MAT-101', N'p1A', 5, '07:30', '09:00', N'Aula 101'),
    (N'MAT-101', N'p1B', 4, '07:30', '09:00', N'Aula 102'),
    (N'MAT-101', N'p6A', 1, '13:30', '15:00', N'Aula 103'),
    (N'MAT-101', N'p6A', 3, '13:30', '15:00', N'Aula 103'),
    (N'MAT-101', N'p6A', 5, '13:30', '15:00', N'Aula 103'),
    (N'LEN-101', N'p1B', 3, '09:15', '10:45', N'Aula 102'),
    (N'LEN-101', N'p2A', 4, '09:15', '10:45', N'Aula 101'),
    (N'LEN-101', N'p6A', 2, '15:15', '16:45', N'Aula 103'),
    (N'CNT-101', N'p1B', 5, '09:15', '10:45', N'Laboratorio de Ciencias'),
    (N'CNT-101', N'p6A', 4, '13:30', '15:00', N'Laboratorio de Ciencias'),
    (N'SOC-101', N'p1A', 3, '11:00', '12:30', N'Aula 101'),
    (N'SOC-101', N'p1B', 2, '11:00', '12:30', N'Aula 102'),
    (N'SOC-101', N'p2A', 1, '09:15', '10:45', N'Aula 101'),
    (N'SOC-101', N'p6A', 1, '15:15', '16:45', N'Aula 103'),
    (N'ING-101', N'p1A', 4, '11:00', '12:30', N'Aula 101'),
    (N'ING-101', N'p1B', 1, '11:00', '12:30', N'Aula 102'),
    (N'ING-101', N'p2A', 3, '07:30', '09:00', N'Aula 104'),
    (N'ING-101', N'p6A', 3, '15:15', '16:45', N'Aula 103'),
    (N'EFD-101', N'p1A', 2, '07:30', '09:00', N'Cancha polifuncional'),
    (N'EFD-101', N'p1B', 3, '07:30', '09:00', N'Cancha polifuncional'),
    (N'EFD-101', N'p6A', 5, '15:15', '16:45', N'Cancha polifuncional'),
    (N'FIS-101', N'p2A', 5, '07:30', '09:00', N'Laboratorio de Ciencias');

INSERT INTO BloqueHorario (idAsignacionDocente, idEspacio, diaSemana, horaInicio, horaFin)
SELECT a.idAsignacionDocente, e.idEspacio, b.dia, b.ini, b.fin
FROM @bloq b
JOIN @par p ON p.clave = b.clave
JOIN Materia m ON m.codigo = b.codigo
JOIN AsignacionDocente a ON a.idMateria = m.idMateria AND a.idParalelo = p.idParalelo AND a.idGestion = @g2026 AND a.estado = N'Vigente'
LEFT JOIN Espacio e ON e.nombre = b.espacio
WHERE NOT EXISTS (SELECT 1 FROM BloqueHorario x WHERE x.idAsignacionDocente = a.idAsignacionDocente
                  AND x.diaSemana = b.dia AND x.horaInicio = b.ini);

/* --------------------------------------------------------------------------
   7. Calificaciones de los tres trimestres (La Isla)
      Cada estudiante tiene un nivel propio (48 a 92) y cada nota varía ±10.
      En el 3er trimestre (abierto) aún no hay notas de tareas: se ponen en vivo.
   -------------------------------------------------------------------------- */
INSERT INTO Calificacion (idInscripcion, idAsignacionDocente, idPeriodo, idTipoEvaluacion, descripcion, nota, fechaRegistro, estado, observacion)
SELECT x.idInscripcion, x.idAsignacionDocente, x.idPeriodo, x.idTipoEvaluacion, x.descripcion,
       CASE WHEN x.v < 20 THEN 20 WHEN x.v > 100 THEN 100 ELSE x.v END,
       x.fecha, N'Publicada',
       CASE WHEN x.v < 51 THEN N'Debe reforzar' END
FROM (
    SELECT i.idInscripcion, a.idAsignacionDocente, pe.idPeriodo, te.idTipoEvaluacion,
           te.nombre + N' ' + CASE pe.numero WHEN 1 THEN N'1er' WHEN 2 THEN N'2do' ELSE N'3er' END + N' trimestre' AS descripcion,
           48 + ABS(CHECKSUM(i.idInscripcion * 7919)) % 45
              + ABS(CHECKSUM(i.idInscripcion, a.idAsignacionDocente, pe.numero, te.idTipoEvaluacion)) % 21 - 10 AS v,
           DATEADD(HOUR, 10, CAST(DATEADD(DAY, CASE te.nombre WHEN N'Examen' THEN -7 WHEN N'Tarea' THEN -15 ELSE -25 END,
                                          pe.fechaFin) AS DATETIME2(0))) AS fecha
    FROM Inscripcion i
    JOIN AsignacionDocente a ON a.idParalelo = i.idParalelo AND a.idGestion = i.idGestion AND a.estado = N'Vigente'
    JOIN Periodo pe ON pe.idGestion = i.idGestion
    CROSS JOIN TipoEvaluacion te
    LEFT JOIN Retiro r ON r.idInscripcion = i.idInscripcion
    WHERE i.idGestion = @g2026
      AND (i.estado = N'Activa' OR (i.estado = N'Retirada' AND pe.fechaFin < r.fecha))
      AND NOT (pe.numero = 3 AND te.nombre = N'Tarea')
      AND NOT EXISTS (SELECT 1 FROM Calificacion c WHERE c.idInscripcion = i.idInscripcion
                      AND c.idAsignacionDocente = a.idAsignacionDocente AND c.idPeriodo = pe.idPeriodo
                      AND c.idTipoEvaluacion = te.idTipoEvaluacion)
) x;

/* --------------------------------------------------------------------------
   8. Tareas y entregas (La Isla)
   -------------------------------------------------------------------------- */
DECLARE @tar TABLE (codigo NVARCHAR(15), clave NVARCHAR(5), titulo NVARCHAR(150), descripcion NVARCHAR(1000),
                    pub DATETIME2(0), entrega DATETIME2(0), estado NVARCHAR(20));
INSERT INTO @tar VALUES
    (N'MAT-101', N'p1A', N'Problemas de sistemas de ecuaciones', N'Resolver los problemas 1 al 12 de la guía por el método de sustitución.', '2026-12-02T08:00:00', '2026-12-10T23:59:00', N'Publicada'),
    (N'MAT-101', N'p1B', N'Guía de factorización', N'Factorizar los 25 ejercicios de la guía y verificar con productos notables.', '2026-11-23T08:00:00', '2026-11-30T23:59:00', N'Cerrada'),
    (N'MAT-101', N'p1B', N'Práctica de productos notables', N'Desarrollar los ejercicios de la página 84 del texto.', '2026-12-03T08:00:00', '2026-12-11T23:59:00', N'Publicada'),
    (N'MAT-101', N'p6A', N'Fracciones y decimales', N'Convertir fracciones a decimales y resolver los problemas de aplicación.', '2026-11-25T14:00:00', '2026-12-02T23:59:00', N'Cerrada'),
    (N'LEN-101', N'p1B', N'Lectura: Juan de la Rosa, capítulos 1 al 5', N'Resumen de una página y ficha de personajes.', '2026-11-18T09:00:00', '2026-11-28T23:59:00', N'Cerrada'),
    (N'CNT-101', N'p1A', N'Informe de laboratorio: la célula', N'Informe con dibujos de lo observado en el microscopio.', '2026-11-16T08:00:00', '2026-11-26T23:59:00', N'Cerrada'),
    (N'ING-101', N'p1A', N'Writing: my daily routine', N'Write 120 words about your daily routine using the present simple.', '2026-12-01T11:00:00', '2026-12-09T23:59:00', N'Publicada'),
    (N'SOC-101', N'p2A', N'Línea de tiempo de la independencia de Bolivia', N'Línea de tiempo ilustrada de 1809 a 1825.', '2026-11-20T09:15:00', '2026-11-30T23:59:00', N'Cerrada');

DECLARE @tareasNuevas TABLE (idTarea INT, idAsignacionDocente INT, pub DATETIME2(0), entrega DATETIME2(0), estado NVARCHAR(20));
INSERT INTO Tarea (idAsignacionDocente, titulo, descripcion, fechaPublicacion, fechaEntrega, esCalificada, estado)
OUTPUT inserted.idTarea, inserted.idAsignacionDocente, inserted.fechaPublicacion, inserted.fechaEntrega, inserted.estado INTO @tareasNuevas
SELECT a.idAsignacionDocente, t.titulo, t.descripcion, t.pub, t.entrega, 1, t.estado
FROM @tar t JOIN @par p ON p.clave = t.clave JOIN Materia m ON m.codigo = t.codigo
JOIN AsignacionDocente a ON a.idMateria = m.idMateria AND a.idParalelo = p.idParalelo AND a.idGestion = @g2026 AND a.estado = N'Vigente';

INSERT INTO EntregaTarea (idTarea, idInscripcion, idCalificacion, estadoEntrega, fechaEntrega, observacion)
SELECT t.idTarea, i.idInscripcion, NULL, x.estado,
       CASE x.estado
            WHEN N'Entregado' THEN CASE WHEN t.estado = N'Cerrada' THEN DATEADD(HOUR, -(k.h * 5), t.entrega)
                                        ELSE DATEADD(HOUR, 30 + k.h * 6, t.pub) END
            WHEN N'FueraDePlazo' THEN DATEADD(HOUR, 14, t.entrega)
       END,
       CASE x.estado WHEN N'FueraDePlazo' THEN N'Entregó un día tarde' WHEN N'NoEntregado' THEN N'Sin entrega' END
FROM @tareasNuevas t
JOIN AsignacionDocente a ON a.idAsignacionDocente = t.idAsignacionDocente
JOIN Inscripcion i ON i.idParalelo = a.idParalelo AND i.idGestion = a.idGestion AND i.estado = N'Activa'
CROSS APPLY (SELECT ABS(CHECKSUM(t.idTarea, i.idInscripcion)) % 10 AS h) k
CROSS APPLY (SELECT CASE WHEN t.estado = N'Cerrada' THEN CASE k.h WHEN 0 THEN N'NoEntregado' WHEN 1 THEN N'FueraDePlazo' ELSE N'Entregado' END
                         ELSE CASE WHEN k.h < 4 THEN N'Entregado' ELSE N'Pendiente' END END AS estado) x;

/* --------------------------------------------------------------------------
   9. Asistencia del 3 de noviembre al 4 de diciembre (La Isla)
      Nicolás Céspedes (1ro A) y Rodrigo Suárez (2do A) faltan seguido:
      sirven para mostrar las faltas recurrentes y las justificaciones.
   -------------------------------------------------------------------------- */
DECLARE @dias TABLE (fecha DATE PRIMARY KEY);
INSERT INTO @dias (fecha)
SELECT DATEADD(DAY, n, CAST('2026-11-03' AS DATE))
FROM (SELECT TOP (32) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS n FROM sys.all_objects) x;

DECLARE @problema TABLE (idEstudiante INT PRIMARY KEY);
INSERT INTO @problema SELECT idPersona FROM Persona WHERE ci IN (N'13457004', N'13457022');

DECLARE @ses TABLE (idSesionClase INT PRIMARY KEY, idBloque INT, fecha DATE, idUsuario INT);
INSERT INTO SesionClase (idBloque, idUsuarioRegistro, fecha, horaRegistro, estado)
OUTPUT inserted.idSesionClase, inserted.idBloque, inserted.fecha, inserted.idUsuarioRegistro INTO @ses
SELECT b.idBloque, u.idUsuario, d.fecha,
       DATEADD(SECOND, DATEDIFF(SECOND, CAST('00:00' AS TIME(0)), b.horaInicio) + 480, CAST(d.fecha AS DATETIME2(0))),
       N'Cerrada'
FROM BloqueHorario b
JOIN AsignacionDocente a ON a.idAsignacionDocente = b.idAsignacionDocente
JOIN Usuario u ON u.idPersona = a.idDocente
JOIN @dias d ON DATEDIFF(DAY, '19000101', d.fecha) % 7 + 1 = b.diaSemana   -- 1900-01-01 fue lunes
WHERE a.idGestion = @g2026 AND a.estado = N'Vigente'
  AND a.idParalelo IN (SELECT idParalelo FROM @par WHERE clave IN (N'p1A', N'p1B', N'p2A', N'p6A'))
  AND NOT EXISTS (SELECT 1 FROM SesionClase s WHERE s.idBloque = b.idBloque AND s.fecha = d.fecha);

INSERT INTO AsistenciaEstudiante (idSesionClase, idInscripcion, estado, horaLlegada, justificado)
SELECT s.idSesionClase, i.idInscripcion, x.estado,
       CASE x.estado WHEN N'Falta' THEN NULL
                     WHEN N'Atraso' THEN DATEADD(MINUTE, 11 + k.h % 15, b.horaInicio)
                     ELSE DATEADD(MINUTE, -(k.h % 6), b.horaInicio) END,
       0
FROM @ses s
JOIN BloqueHorario b ON b.idBloque = s.idBloque
JOIN AsignacionDocente a ON a.idAsignacionDocente = b.idAsignacionDocente
JOIN Inscripcion i ON i.idParalelo = a.idParalelo AND i.idGestion = a.idGestion AND i.estado = N'Activa'
CROSS APPLY (SELECT ABS(CHECKSUM(s.idSesionClase, i.idInscripcion)) % 100 AS h,
                    CASE WHEN i.idEstudiante IN (SELECT idEstudiante FROM @problema) THEN 1 ELSE 0 END AS prob) k
CROSS APPLY (SELECT CASE WHEN k.h < CASE k.prob WHEN 1 THEN 30 ELSE 5 END THEN N'Falta'
                         WHEN k.h < CASE k.prob WHEN 1 THEN 40 ELSE 12 END THEN N'Atraso'
                         ELSE N'Presente' END AS estado) x;

-- Justificaciones: aprobadas en noviembre, una rechazada y pendientes de esta semana
INSERT INTO Justificacion (idAsistencia, idTutorPresenta, idUsuarioValida, motivo, fechaPresentacion, fechaRegistro, estado)
SELECT ae.idAsistencia, et.idTutor,
       CASE WHEN x.estado = N'Pendiente' THEN NULL ELSE s.idUsuario END,
       CASE WHEN x.estado = N'Rechazada' THEN N'Sin documento de respaldo'
            ELSE CASE ABS(CHECKSUM(ae.idAsistencia)) % 4
                      WHEN 0 THEN N'Cita médica (certificado adjunto)'
                      WHEN 1 THEN N'Enfermedad: resfrío con fiebre'
                      WHEN 2 THEN N'Viaje familiar por emergencia'
                      ELSE N'Trámite de documentos personales' END END,
       DATEADD(DAY, 1, s.fecha),
       DATEADD(MINUTE, 510, CAST(DATEADD(DAY, 1, s.fecha) AS DATETIME2(0))),
       x.estado
FROM AsistenciaEstudiante ae
JOIN @ses s ON s.idSesionClase = ae.idSesionClase
JOIN Inscripcion i ON i.idInscripcion = ae.idInscripcion
JOIN EstudianteTutor et ON et.idEstudiante = i.idEstudiante AND et.esContactoPrincipal = 1
CROSS APPLY (SELECT CASE WHEN i.idEstudiante IN (SELECT idEstudiante FROM @problema) THEN 1 ELSE 0 END AS prob) k
CROSS APPLY (SELECT CASE
        WHEN k.prob = 0 AND s.fecha < '2026-12-01' AND ABS(CHECKSUM(ae.idAsistencia)) % 2 = 0 THEN N'Aprobada'
        WHEN k.prob = 1 AND s.fecha >= '2026-12-01' THEN N'Pendiente'
        WHEN k.prob = 1 AND s.fecha < '2026-11-15' AND ABS(CHECKSUM(ae.idAsistencia)) % 3 = 0 THEN N'Rechazada'
     END AS estado) x
WHERE ae.estado = N'Falta' AND x.estado IS NOT NULL;

UPDATE ae SET justificado = 1
FROM AsistenciaEstudiante ae
JOIN @ses s ON s.idSesionClase = ae.idSesionClase
JOIN Justificacion j ON j.idAsistencia = ae.idAsistencia AND j.estado = N'Aprobada';

-- Aviso a los tutores por faltas recurrentes
INSERT INTO Notificacion (idPersonaDestino, tipo, asunto, mensaje, canal, fechaCreacion, fechaEnvio, estado, intentos, entidadReferencia, idReferencia)
SELECT et.idTutor, N'FaltasRecurrentes', N'Faltas recurrentes de ' + p.nombres + N' ' + LEFT(p.apellidos, CHARINDEX(N' ', p.apellidos + N' ') - 1),
       p.nombres + N' ' + p.apellidos + N' (' + c.nombre + N' ' + pa.letra + N') acumula más de 3 faltas en noviembre. Comuníquese con dirección.',
       N'Correo', '2026-11-27T08:00:00', '2026-11-27T08:00:04', N'Enviada', 1, N'Inscripcion', i.idInscripcion
FROM @problema pr
JOIN Persona p ON p.idPersona = pr.idEstudiante
JOIN Inscripcion i ON i.idEstudiante = pr.idEstudiante AND i.idGestion = @g2026 AND i.estado = N'Activa'
JOIN Paralelo pa ON pa.idParalelo = i.idParalelo JOIN Curso c ON c.idCurso = pa.idCurso
JOIN EstudianteTutor et ON et.idEstudiante = pr.idEstudiante AND et.esContactoPrincipal = 1;

/* --------------------------------------------------------------------------
   10. Solicitudes de autorización al Director (La Isla)
   -------------------------------------------------------------------------- */
INSERT INTO SolicitudAutorizacion (idUsuarioSolicitante, idUsuarioAprobador, idCalificacion, tipo, motivo, valorPropuesto, estado, fechaSolicitud, fechaRespuesta)
SELECT TOP (1) u.idUsuario, NULL, c.idCalificacion, N'ModificarNota',
       N'Al revisar el examen se omitió sumar la pregunta 5 (periodo cerrado)',
       CAST(CAST(CASE WHEN c.nota + 6 > 100 THEN 100 ELSE c.nota + 6 END AS INT) AS NVARCHAR(10)),
       N'Pendiente', '2026-12-04T09:00:00', NULL
FROM Calificacion c
JOIN Inscripcion i ON i.idInscripcion = c.idInscripcion
JOIN Persona p ON p.idPersona = i.idEstudiante AND p.ci = N'13457011'
JOIN AsignacionDocente a ON a.idAsignacionDocente = c.idAsignacionDocente
JOIN Materia m ON m.idMateria = a.idMateria AND m.codigo = N'LEN-101'
JOIN Periodo pe ON pe.idPeriodo = c.idPeriodo AND pe.numero = 2
JOIN TipoEvaluacion te ON te.idTipoEvaluacion = c.idTipoEvaluacion AND te.nombre = N'Examen'
JOIN Usuario u ON u.idPersona = a.idDocente;

INSERT INTO SolicitudAutorizacion (idUsuarioSolicitante, idUsuarioAprobador, idCalificacion, tipo, motivo, valorPropuesto, estado, fechaSolicitud, fechaRespuesta)
SELECT TOP (1) u.idUsuario, @uDirectora, c.idCalificacion, N'ModificarNota',
       N'El estudiante presentó un trabajo de recuperación',
       CAST(CAST(CASE WHEN c.nota + 15 > 100 THEN 100 ELSE c.nota + 15 END AS INT) AS NVARCHAR(10)),
       N'Rechazada', '2026-09-08T10:30:00', '2026-09-09T12:00:00'
FROM Calificacion c
JOIN Inscripcion i ON i.idInscripcion = c.idInscripcion
JOIN Persona p ON p.idPersona = i.idEstudiante AND p.ci = N'13457008'
JOIN AsignacionDocente a ON a.idAsignacionDocente = c.idAsignacionDocente
JOIN Materia m ON m.idMateria = a.idMateria AND m.codigo = N'CNT-101'
JOIN Periodo pe ON pe.idPeriodo = c.idPeriodo AND pe.numero = 1
JOIN TipoEvaluacion te ON te.idTipoEvaluacion = c.idTipoEvaluacion AND te.nombre = N'Examen'
JOIN Usuario u ON u.idPersona = a.idDocente;

/* --------------------------------------------------------------------------
   11. Biblioteca: recursos y ejemplares (Estrella)
   -------------------------------------------------------------------------- */
DECLARE @rec TABLE (codigo NVARCHAR(20), nombre NVARCHAR(150), tipo NVARCHAR(20), descripcion NVARCHAR(400), ubicacion NVARCHAR(100),
                    fecha DATE, autor NVARCHAR(150), editorial NVARCHAR(100), anio INT, materia NVARCHAR(15), formato NVARCHAR(50),
                    nivel NVARCHAR(20), cantidad INT);
INSERT INTO @rec VALUES
    (N'LIB-003', N'El principito', N'Libro', N'Novela corta - plan lector de primaria', N'Estante B-1', '2025-03-12', N'Antoine de Saint-Exupéry', N'Emecé', 1943, NULL, NULL, NULL, 4),
    (N'LIB-004', N'Juan de la Rosa', N'Libro', N'Novela histórica boliviana - plan lector', N'Estante B-2', '2025-03-12', N'Nataniel Aguirre', N'Gisbert', 1885, NULL, NULL, NULL, 3),
    (N'LIB-005', N'Raza de bronce', N'Libro', N'Novela boliviana - plan lector de secundaria', N'Estante B-2', '2025-03-12', N'Alcides Arguedas', N'Gisbert', 1919, NULL, NULL, NULL, 2),
    (N'LIB-006', N'Física General', N'Libro', N'Texto de consulta de física', N'Estante A-2', '2025-04-15', N'Héctor Pérez Montiel', N'Grupo Editorial Patria', 2015, NULL, NULL, NULL, 3),
    (N'LIB-007', N'Química', N'Libro', N'Texto de consulta de química general', N'Estante A-2', '2025-04-15', N'Raymond Chang', N'McGraw-Hill', 2013, NULL, NULL, NULL, 2),
    (N'LIB-008', N'Historia de Bolivia', N'Libro', N'Texto de consulta de historia', N'Estante C-1', '2025-04-15', N'José de Mesa, Teresa Gisbert y Carlos D. Mesa', N'Gisbert', 2012, NULL, NULL, NULL, 3),
    (N'LIB-009', N'Diccionario Español-Inglés', N'Libro', N'Diccionario bilingüe escolar', N'Estante D-1', '2025-05-06', N'Larousse', N'Larousse', 2018, NULL, NULL, NULL, 4),
    (N'LIB-010', N'Aritmética de Baldor', N'Libro', N'Texto de consulta de aritmética', N'Estante A-1', '2025-05-06', N'Aurelio Baldor', N'Grupo Editorial Patria', 2017, NULL, NULL, NULL, 3),
    (N'LIB-011', N'Atlas de Bolivia', N'Libro', N'Atlas geográfico escolar', N'Estante C-2', '2025-05-06', N'Instituto Geográfico Militar', N'IGM', 2019, NULL, NULL, NULL, 2),
    (N'LIB-012', N'Don Quijote de la Mancha (edición escolar)', N'Libro', N'Edición adaptada para secundaria', N'Estante B-3', '2025-06-02', N'Miguel de Cervantes', N'Santillana', 2015, NULL, NULL, NULL, 2),
    (N'MD-003', N'Kit de geometría para pizarra', N'MaterialDidactico', N'Regla, escuadras, transportador y compás de madera', N'Depósito de material', '2025-06-10', NULL, NULL, NULL, N'MAT-101', N'Kit', N'Secundaria', 2),
    (N'MD-004', N'Globo terráqueo', N'MaterialDidactico', N'Globo político de 30 cm', N'Depósito de material', '2025-06-10', NULL, NULL, NULL, N'SOC-101', N'Modelo', N'Primaria', 2),
    (N'MD-005', N'Esqueleto humano a escala', N'MaterialDidactico', N'Modelo anatómico de 85 cm', N'Laboratorio - armario 1', '2025-07-01', NULL, NULL, NULL, N'CNT-101', N'Modelo', N'Secundaria', 1),
    (N'MD-006', N'Proyector multimedia', N'MaterialDidactico', N'Proyector con cable HDMI y control remoto', N'Biblioteca - mostrador', '2025-07-01', NULL, NULL, NULL, NULL, N'Equipo', NULL, 2),
    (N'MD-007', N'Balón de vóleibol', N'MaterialDidactico', N'Balón oficial de vóleibol escolar', N'Depósito de deportes', '2025-08-04', NULL, NULL, NULL, N'EFD-101', N'Equipo', N'Secundaria', 6);

INSERT INTO Recurso (codigo, nombre, tipo, descripcion, estado, ubicacion, fechaRegistro)
SELECT codigo, nombre, tipo, descripcion, N'Disponible', ubicacion, fecha FROM @rec r
WHERE NOT EXISTS (SELECT 1 FROM Recurso x WHERE x.codigo = r.codigo);

INSERT INTO Libro (idRecurso, autor, isbn, editorial, anioPublicacion)
SELECT x.idRecurso, r.autor, NULL, r.editorial, r.anio
FROM @rec r JOIN Recurso x ON x.codigo = r.codigo
WHERE r.tipo = N'Libro' AND NOT EXISTS (SELECT 1 FROM Libro l WHERE l.idRecurso = x.idRecurso);

INSERT INTO MaterialDidactico (idRecurso, idMateria, formato, nivel)
SELECT x.idRecurso, m.idMateria, r.formato, r.nivel
FROM @rec r JOIN Recurso x ON x.codigo = r.codigo LEFT JOIN Materia m ON m.codigo = r.materia
WHERE r.tipo = N'MaterialDidactico' AND NOT EXISTS (SELECT 1 FROM MaterialDidactico d WHERE d.idRecurso = x.idRecurso);

INSERT INTO Ejemplar (idRecurso, codigoInventario, estado)
SELECT x.idRecurso, r.codigo + N'-' + RIGHT(N'0' + CAST(n.n AS NVARCHAR(2)), 2), N'Disponible'
FROM @rec r JOIN Recurso x ON x.codigo = r.codigo
JOIN (SELECT TOP (6) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) n ON n.n <= r.cantidad
WHERE NOT EXISTS (SELECT 1 FROM Ejemplar e WHERE e.codigoInventario = r.codigo + N'-' + RIGHT(N'0' + CAST(n.n AS NVARCHAR(2)), 2));

UPDATE Ejemplar SET estado = N'Baja' WHERE codigoInventario = N'LIB-012-02';
UPDATE Ejemplar SET estado = N'EnReparacion' WHERE codigoInventario = N'MD-006-02';

/* --------------------------------------------------------------------------
   12. Préstamos de agosto a diciembre (Estrella)
   -------------------------------------------------------------------------- */
DECLARE @bib INT = (SELECT idPersona FROM Persona WHERE ci = N'7345612');   -- Carmen Vargas, bibliotecaria

DECLARE @pr TABLE (n INT PRIMARY KEY, ci NVARCHAR(20), inv1 NVARCHAR(30), inv2 NVARCHAR(30), tipo NVARCHAR(20),
                   inicio DATETIME2(0), prevista DATETIME2(0), cierre DATETIME2(0), estado NVARCHAR(20),
                   conSolicitud BIT, resultado NVARCHAR(20), obs NVARCHAR(300));
INSERT INTO @pr VALUES
    (1,  N'13457001', N'LIB-003-01', NULL, N'Domicilio', '2026-08-05T10:00:00', '2026-08-12T10:00:00', '2026-08-11T09:30:00', N'Devuelto', 0, N'Bueno', NULL),
    (2,  N'13457010', N'LIB-004-01', NULL, N'Domicilio', '2026-08-10T11:00:00', '2026-08-17T11:00:00', '2026-08-17T10:40:00', N'Devuelto', 0, N'Bueno', NULL),
    (3,  N'6234789',  N'MD-006-01',  NULL, N'Aula',      '2026-08-14T08:00:00', '2026-08-14T12:00:00', '2026-08-14T11:50:00', N'Devuelto', 1, N'Bueno', NULL),
    (4,  N'13457021', N'LIB-008-01', NULL, N'Domicilio', '2026-08-20T09:00:00', '2026-08-27T09:00:00', '2026-08-30T08:15:00', N'Devuelto', 0, N'Bueno', N'Devuelto con 3 días de retraso'),
    (5,  N'13457005', N'LIB-003-02', NULL, N'Domicilio', '2026-09-02T10:15:00', '2026-09-09T10:15:00', '2026-09-08T12:00:00', N'Devuelto', 0, N'Bueno', NULL),
    (6,  N'13457033', N'MD-004-01',  NULL, N'Aula',      '2026-09-04T14:00:00', '2026-09-04T18:00:00', '2026-09-04T17:45:00', N'Devuelto', 1, N'Bueno', NULL),
    (7,  N'13457012', N'LIB-009-01', NULL, N'Domicilio', '2026-09-10T09:30:00', '2026-09-17T09:30:00', '2026-09-16T08:10:00', N'Devuelto', 0, N'Bueno', NULL),
    (8,  N'6789123',  N'LIB-005-01', NULL, N'Domicilio', '2026-09-15T15:00:00', '2026-09-29T15:00:00', '2026-09-26T10:00:00', N'Devuelto', 0, N'Bueno', NULL),
    (9,  N'13457024', N'LIB-006-01', NULL, N'Domicilio', '2026-09-21T10:00:00', '2026-09-28T10:00:00', '2026-09-28T09:20:00', N'Devuelto', 0, N'Bueno', NULL),
    (10, N'13457003', N'LIB-003-03', NULL, N'Domicilio', '2026-10-01T09:00:00', '2026-10-08T09:00:00', '2026-10-07T08:30:00', N'Devuelto', 0, N'Bueno', NULL),
    (11, N'7012345',  N'MD-005-01',  NULL, N'Aula',      '2026-10-06T07:30:00', '2026-10-06T12:00:00', '2026-10-06T11:30:00', N'Devuelto', 1, N'Bueno', NULL),
    (12, N'13457027', N'LIB-008-02', NULL, N'Domicilio', '2026-10-09T10:00:00', '2026-10-16T10:00:00', '2026-10-15T09:00:00', N'Devuelto', 0, N'Bueno', NULL),
    (13, N'13457014', N'LIB-010-01', NULL, N'Domicilio', '2026-10-14T11:00:00', '2026-10-21T11:00:00', '2026-10-21T10:50:00', N'Devuelto', 0, N'Bueno', NULL),
    (14, N'13457031', N'LIB-003-04', NULL, N'Domicilio', '2026-10-19T14:30:00', '2026-10-26T14:30:00', '2026-10-24T15:00:00', N'Devuelto', 0, N'Bueno', NULL),
    (15, N'13456783', N'LIB-009-02', NULL, N'Domicilio', '2026-10-22T10:00:00', '2026-10-29T10:00:00', '2026-10-28T09:40:00', N'Devuelto', 0, N'Bueno', NULL),
    (16, N'13457022', N'LIB-007-01', NULL, N'Domicilio', '2026-10-27T09:00:00', '2026-11-03T09:00:00', '2026-11-03T08:45:00', N'Devuelto', 0, N'Danado', N'Devuelto con páginas arrancadas'),
    (17, N'5934721',  N'MD-007-01',  N'MD-007-02', N'Aula', '2026-11-04T07:30:00', '2026-11-04T09:00:00', '2026-11-04T09:05:00', N'Devuelto', 1, N'Bueno', NULL),
    (18, N'13457007', N'LIB-004-02', NULL, N'Domicilio', '2026-11-05T10:30:00', '2026-11-12T10:30:00', '2026-11-11T11:00:00', N'Devuelto', 0, N'Bueno', NULL),
    (19, N'13457035', N'LIB-011-01', NULL, N'Domicilio', '2026-11-10T14:00:00', '2026-11-17T14:00:00', '2026-11-16T15:20:00', N'Devuelto', 0, N'Bueno', NULL),
    (20, N'13457028', N'LIB-006-02', NULL, N'Domicilio', '2026-11-12T09:15:00', '2026-11-19T09:15:00', '2026-11-19T08:30:00', N'Devuelto', 0, N'Bueno', NULL),
    (21, N'13457018', N'LIB-010-02', NULL, N'Domicilio', '2026-11-17T10:00:00', '2026-11-24T10:00:00', '2026-11-23T09:10:00', N'Devuelto', 0, N'Bueno', NULL),
    -- En curso: vencen esta semana (alertas de preaviso)
    (22, N'13457002', N'LIB-003-01', NULL, N'Domicilio', '2026-12-02T10:00:00', '2026-12-09T10:00:00', NULL, N'Prestado', 1, NULL, NULL),
    (23, N'13457025', N'LIB-008-03', NULL, N'Domicilio', '2026-12-03T11:00:00', '2026-12-10T11:00:00', NULL, N'Prestado', 0, NULL, NULL),
    (24, N'6512347',  N'LIB-009-03', N'LIB-009-04', N'Domicilio', '2026-12-01T12:00:00', '2026-12-15T12:00:00', NULL, N'Prestado', 1, NULL, NULL),
    (25, N'13457030', N'LIB-004-03', NULL, N'Domicilio', '2026-12-04T15:00:00', '2026-12-11T15:00:00', NULL, N'Prestado', 0, NULL, NULL),
    -- Vencidos
    (26, N'13457023', N'LIB-005-02', NULL, N'Domicilio', '2026-11-20T09:00:00', '2026-11-27T09:00:00', NULL, N'Vencido', 0, NULL, NULL),
    (27, N'13457013', N'LIB-010-03', NULL, N'Domicilio', '2026-11-24T10:30:00', '2026-12-01T10:30:00', NULL, N'Vencido', 0, NULL, NULL);

DECLARE @mapSol TABLE (n INT PRIMARY KEY, idSolicitud INT);
MERGE Solicitud AS t
USING (SELECT pr.n, p.idPersona, e.idRecurso, pr.inv2, pr.tipo, pr.inicio, pr.prevista
       FROM @pr pr JOIN Persona p ON p.ci = pr.ci JOIN Ejemplar e ON e.codigoInventario = pr.inv1
       WHERE pr.conSolicitud = 1) AS s
ON 1 = 0
WHEN NOT MATCHED THEN
    INSERT (idPersonaSolicitante, idRecurso, idPersonalAtiende, cantidadSolicitada, cantidadAprobada, tipoPrestamo,
            fechaSolicitud, fechaInicioUso, fechaFinSolicitada, estado, motivoRechazo)
    VALUES (s.idPersona, s.idRecurso, @bib, CASE WHEN s.inv2 IS NULL THEN 1 ELSE 2 END, CASE WHEN s.inv2 IS NULL THEN 1 ELSE 2 END,
            s.tipo, DATEADD(HOUR, -20, s.inicio), s.inicio, s.prevista, N'Aprobada', NULL)
OUTPUT s.n, inserted.idSolicitud INTO @mapSol;

DECLARE @mapPr TABLE (n INT PRIMARY KEY, idPrestamo INT);
MERGE Prestamo AS t
USING (SELECT pr.n, p.idPersona, ms.idSolicitud, pr.inicio, pr.prevista, pr.cierre, pr.estado, pr.obs
       FROM @pr pr JOIN Persona p ON p.ci = pr.ci LEFT JOIN @mapSol ms ON ms.n = pr.n) AS s
ON 1 = 0
WHEN NOT MATCHED THEN
    INSERT (idSolicitud, idPersonaPrestatario, idPersonalEntrega, fechaPrestamo, fechaDevolucionPrevista, fechaCierre, estado, observaciones)
    VALUES (s.idSolicitud, s.idPersona, @bib, s.inicio, s.prevista, s.cierre, s.estado, s.obs)
OUTPUT s.n, inserted.idPrestamo INTO @mapPr;

INSERT INTO DetallePrestamo (idPrestamo, idEjemplar)
SELECT mp.idPrestamo, e.idEjemplar
FROM @pr pr JOIN @mapPr mp ON mp.n = pr.n
CROSS APPLY (VALUES (pr.inv1), (pr.inv2)) v(inv)
JOIN Ejemplar e ON e.codigoInventario = v.inv;

DECLARE @mapDev TABLE (n INT PRIMARY KEY, idDevolucion INT);
MERGE Devolucion AS t
USING (SELECT pr.n, mp.idPrestamo, pr.cierre, pr.obs FROM @pr pr JOIN @mapPr mp ON mp.n = pr.n WHERE pr.estado = N'Devuelto') AS s
ON 1 = 0
WHEN NOT MATCHED THEN
    INSERT (idPrestamo, idPersonalRecibe, fechaDevolucion, observaciones)
    VALUES (s.idPrestamo, @bib, s.cierre, s.obs)
OUTPUT s.n, inserted.idDevolucion INTO @mapDev;

INSERT INTO DetalleDevolucion (idDevolucion, idDetallePrestamo, resultado, observaciones)
SELECT md.idDevolucion, dp.idDetallePrestamo, pr.resultado, CASE WHEN pr.resultado = N'Danado' THEN pr.obs END
FROM @pr pr JOIN @mapDev md ON md.n = pr.n JOIN @mapPr mp ON mp.n = pr.n
JOIN DetallePrestamo dp ON dp.idPrestamo = mp.idPrestamo;

-- Ejemplares que siguen afuera o quedaron dañados
UPDATE e SET estado = N'Prestado'
FROM Ejemplar e
JOIN DetallePrestamo dp ON dp.idEjemplar = e.idEjemplar
JOIN @mapPr mp ON mp.idPrestamo = dp.idPrestamo
JOIN @pr pr ON pr.n = mp.n AND pr.estado IN (N'Prestado', N'Vencido');
UPDATE Ejemplar SET estado = N'Danado' WHERE codigoInventario = N'LIB-007-01';

-- Multas aplicadas: una suspensión ya cumplida y una reposición pendiente
INSERT INTO Restriccion (idPersona, idMulta, idDetalleDevolucion, motivoAplicado, tipoRestriccion, fechaInicio, fechaFin, estado)
SELECT p.idPersona, m.idMulta, dd.idDetalleDevolucion, v.motivo, m.tipoRestriccion, pr.cierre,
       CASE WHEN m.duracionDias IS NULL THEN NULL ELSE DATEADD(DAY, m.duracionDias, pr.cierre) END, v.estado
FROM (VALUES (4, N'Retraso', N'Devolvió Historia de Bolivia con 3 días de retraso', N'Finalizada'),
             (16, N'Dano', N'Química (LIB-007-01) devuelto con páginas arrancadas', N'Vigente')) v(n, causa, motivo, estado)
JOIN @pr pr ON pr.n = v.n
JOIN Persona p ON p.ci = pr.ci
JOIN Multa m ON m.causa = v.causa AND m.activa = 1
JOIN @mapDev md ON md.n = v.n
JOIN DetalleDevolucion dd ON dd.idDevolucion = md.idDevolucion;

-- Solicitudes por atender: pendientes, aprobadas sin entregar y una rechazada
INSERT INTO Solicitud (idPersonaSolicitante, idRecurso, idPersonalAtiende, cantidadSolicitada, cantidadAprobada, tipoPrestamo,
                       fechaSolicitud, fechaInicioUso, fechaFinSolicitada, estado, motivoRechazo)
SELECT p.idPersona, r.idRecurso, CASE WHEN v.estado = N'Pendiente' THEN NULL ELSE @bib END, v.cant,
       CASE WHEN v.estado = N'Aprobada' THEN v.cant END, v.tipo, v.solicitud, v.inicio, v.fin, v.estado, v.rechazo
FROM (VALUES
        (N'13457009', N'LIB-012', 1, N'Domicilio', CAST('2026-12-04T16:20:00' AS DATETIME2(0)), CAST('2026-12-08T10:00:00' AS DATETIME2(0)), CAST('2026-12-15T10:00:00' AS DATETIME2(0)), N'Pendiente', NULL),
        (N'5934721',  N'MD-007',  4, N'Aula',      CAST('2026-12-05T08:00:00' AS DATETIME2(0)), CAST('2026-12-09T07:30:00' AS DATETIME2(0)), CAST('2026-12-09T09:00:00' AS DATETIME2(0)), N'Pendiente', NULL),
        (N'13457034', N'LIB-003', 1, N'Domicilio', CAST('2026-12-05T15:10:00' AS DATETIME2(0)), CAST('2026-12-08T14:00:00' AS DATETIME2(0)), CAST('2026-12-15T14:00:00' AS DATETIME2(0)), N'Pendiente', NULL),
        (N'6871234',  N'MD-004',  2, N'Aula',      CAST('2026-12-04T10:00:00' AS DATETIME2(0)), CAST('2026-12-08T11:00:00' AS DATETIME2(0)), CAST('2026-12-08T12:30:00' AS DATETIME2(0)), N'Aprobada', NULL),
        (N'13457011', N'LIB-006', 1, N'Domicilio', CAST('2026-12-04T11:30:00' AS DATETIME2(0)), CAST('2026-12-08T09:00:00' AS DATETIME2(0)), CAST('2026-12-15T09:00:00' AS DATETIME2(0)), N'Aprobada', NULL),
        (N'13457022', N'LIB-007', 1, N'Domicilio', CAST('2026-12-03T09:40:00' AS DATETIME2(0)), CAST('2026-12-04T09:00:00' AS DATETIME2(0)), CAST('2026-12-11T09:00:00' AS DATETIME2(0)), N'Rechazada', N'Tiene pendiente la reposición de un ejemplar dañado')
     ) v(ci, codigo, cant, tipo, solicitud, inicio, fin, estado, rechazo)
JOIN Persona p ON p.ci = v.ci
JOIN Recurso r ON r.codigo = v.codigo;

-- Avisos de préstamos vencidos
INSERT INTO Notificacion (idPersonaDestino, tipo, asunto, mensaje, canal, fechaCreacion, fechaEnvio, estado, intentos, entidadReferencia, idReferencia)
SELECT p.idPersona, N'AlertaDevolucion', N'Préstamo vencido',
       N'Tu préstamo de ' + rc.nombre + N' venció el ' + CONVERT(NVARCHAR(10), pr.prevista, 103) + N'. Devuélvelo en biblioteca.',
       N'Sistema', DATEADD(DAY, 1, pr.prevista), DATEADD(SECOND, 3, DATEADD(DAY, 1, pr.prevista)), N'Enviada', 1, N'Prestamo', mp.idPrestamo
FROM @pr pr JOIN @mapPr mp ON mp.n = pr.n JOIN Persona p ON p.ci = pr.ci
JOIN Ejemplar e ON e.codigoInventario = pr.inv1 JOIN Recurso rc ON rc.idRecurso = e.idRecurso
WHERE pr.estado = N'Vencido';

COMMIT TRANSACTION;

/* --------------------------------------------------------------------------
   Resumen
   -------------------------------------------------------------------------- */
SELECT N'Estudiantes' AS dato, COUNT(*) AS total FROM Estudiante
UNION ALL SELECT N'Inscripciones 2026 activas', COUNT(*) FROM Inscripcion WHERE idGestion = @g2026 AND estado = N'Activa'
UNION ALL SELECT N'Inscripciones 2027', COUNT(*) FROM Inscripcion WHERE idGestion = @g2027
UNION ALL SELECT N'Materias', COUNT(*) FROM Materia
UNION ALL SELECT N'Asignaciones docentes', COUNT(*) FROM AsignacionDocente
UNION ALL SELECT N'Calificaciones', COUNT(*) FROM Calificacion
UNION ALL SELECT N'Tareas', COUNT(*) FROM Tarea
UNION ALL SELECT N'Sesiones de clase', COUNT(*) FROM SesionClase
UNION ALL SELECT N'Registros de asistencia', COUNT(*) FROM AsistenciaEstudiante
UNION ALL SELECT N'Justificaciones', COUNT(*) FROM Justificacion
UNION ALL SELECT N'Recursos de biblioteca', COUNT(*) FROM Recurso
UNION ALL SELECT N'Ejemplares', COUNT(*) FROM Ejemplar
UNION ALL SELECT N'Préstamos', COUNT(*) FROM Prestamo
UNION ALL SELECT N'Solicitudes de préstamo', COUNT(*) FROM Solicitud;
GO
