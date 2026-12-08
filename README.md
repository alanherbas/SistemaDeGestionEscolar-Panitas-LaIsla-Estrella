# Sistema de Gestión Escolar — integración de los 3 grupos

Una sola aplicación ASP.NET Core Razor Pages (.NET 10) y una sola base SQL Server (`GestionEscolar3Grupos`)
con los módulos de los tres grupos:

| Grupo | Módulo | Dónde vive |
|---|---|---|
| **Panitas** | Gestión académica e inscripciones (CU01–CU09) | `Pages/Academico`, `Pages/MallaCurricular`, `Pages/Inscripciones`, `Pages/Retiros`, `Pages/Director/EstudiantesInscritos`, `Modulos/CatalogoAcademico`, `Modulos/Malla`, `Modulos/Inscripciones`, `Controllers`, `Data` |
| **La Isla** | Calificaciones, tareas, asistencia, justificaciones y autorizaciones | `Pages/Profesor`, `Pages/Director`, `Pages/Secretaria`, `Pages/Estudiante`, `Pages/Tutor`, `Servicios`, `Datos` |
| **Estrella** | Biblioteca y recursos (+ API `/api/estrella`) | `Pages/Estrella`, `Pages/Cuenta`, `Modulos/Estrella` |

Lo común a los tres está en `Program.cs` y `Seguridad/` (sesión única, políticas, usuario actual y menú integrado).

## Requisitos

- SDK de .NET 10.
- SQL Server local (la configuración usa `localhost` con autenticación de Windows) y `sqlcmd`.
- Para SQL Express cambie `Server=localhost` por `Server=.\\SQLEXPRESS` en `SistemaDeGestionEscolar/appsettings.json`
  (o use la variable de entorno `ConnectionStrings__GestionEscolar`).

## 1. Crear la base de datos

Desde la raíz del repositorio, en este orden:

1. `01` **borra y vuelve a crear** `GestionEscolar3Grupos` con el esquema y los datos base de los tres grupos.
2. `02` agrega los casos de prueba de CU07/CU08.
3. `03` carga los **datos de la exposición**: un año escolar 2026 casi terminado. Incluye 38 estudiantes más con sus
   tutores, docentes nuevos y un subdirector, notas de los tres trimestres, tareas con entregas, asistencia de
   noviembre y diciembre, justificaciones y movimiento de la biblioteca (préstamos devueltos, en curso y vencidos,
   solicitudes y multas). Si los datos ya están, no hace nada. Las únicas inscripciones 2027 son las cuatro del
   script `02`: como esas clases empiezan el 01/02/2027, se dan de baja con **Anular**, no con Registrar retiro.

```powershell
sqlcmd -S localhost -E -I -f 65001 -i database\01_GestionEscolar_3Grupos_SQLServer.sql
```

```powershell
sqlcmd -S localhost -E -I -f 65001 -d GestionEscolar3Grupos -i database\02_DatosPrueba_CU07_CU08.sql
```

```powershell
sqlcmd -S localhost -E -I -f 65001 -i database\03_DatosExposicion.sql
```

`-I` activa `QUOTED_IDENTIFIER` (necesario para los índices filtrados) y `-f 65001` lee los scripts en UTF-8.

## 2. Ejecutar

```powershell
dotnet run --project SistemaDeGestionEscolar
```

O abra `SistemaDeGestionEscolar.slnx` en Visual Studio y ejecute el perfil `http`. La aplicación pide iniciar sesión.

Los datos de ejemplo corresponden a la gestión 2026, que termina el 11/12/2026. Para mostrar una fecha y hora
concretas, fije `Reloj:FechaHoraSimulada` en `appsettings.json`. Por ejemplo, con `2026-12-09T08:00:00` (miércoles),
la profesora `lfernandez` tiene una "clase en curso" (Matemática, 1ro de Secundaria A) y puede registrar la asistencia
en vivo. Los adjuntos se guardan en `App_Data/archivos` (`Archivos:RutaBase`).

## 3. Iniciar sesión

Hay dos formas, y las dos crean la **misma** cookie de sesión (`GestionEscolar.Sesion`):

- **`/Acceso` (solo en Development):** selector de usuarios de prueba, sin contraseña. Es el inicio de sesión
  simulado de La Isla, extendido a todos los roles.
- **`/Cuenta/IniciarSesion`:** usuario y contraseña (hash PBKDF2), el inicio de sesión de Estrella. Las cuentas con
  contraseña se crean una sola vez con:

```powershell
dotnet run --project SistemaDeGestionEscolar -- --aprovisionar-cuentas --servidor localhost
```

El comando pide en la terminal la contraseña de `estrella.prueba.estudiante`, `estrella.prueba.director` y
`estrella.prueba.bibliotecario`. Guárdelas en un archivo `*.local.txt` (ignorado por git), nunca en el repositorio.

### Usuarios de prueba y qué ve cada rol

| Usuario | Rol | Módulos |
|---|---|---|
| `mquiroga` | Director | Todo: catálogo y malla (CU01–CU04), inscripciones, anulación y retiros (CU05–CU09), panel de La Isla, biblioteca |
| `fcastro` | Subdirector | Malla curricular, inscripciones, anulación (CU07) y retiros |
| `jmamani` | Secretario | Registrar/buscar/modificar inscripciones y retiros (CU05, CU06, CU08), boletas |
| `drojas` | Administrativo | Registrar/buscar/modificar inscripciones y retiros (CU05, CU06, CU08) |
| `lfernandez`, `rgutierrez`, `psuarez`, `gmontano`, `osalvatierra`, `vanez`, `hchoque` | Docente | Calificaciones, tareas, asistencia, justificaciones, reportes, solicitudes; catálogo y préstamos personales de biblioteca |
| `cvargas` | Bibliotecario | Biblioteca completa: inventario, solicitudes, préstamos, devoluciones, historial, estadísticas, multas, alertas |
| `rperez`, `mgutierrez` | Tutor | Consulta de malla curricular; calificaciones y asistencia de sus hijos (`mgutierrez` tiene dos: Andrea y Alejandro) |
| `vperez`, `agutierrez` | Estudiante | Consulta de malla curricular; calificaciones, tareas y horario; catálogo, solicitudes y préstamos de biblioteca |

La anulación de inscripciones (CU07) es exclusiva de Director/Subdirector. El menú lateral muestra a cada usuario
solo lo que su rol puede abrir.
La consulta de malla (CU04) permite Director, Subdirector, Estudiante y Tutor; la asignación (CU03) continúa
reservada a Director/Subdirector.

Todos los roles pueden abrir **Avisos personales → Notificaciones** para consultar únicamente los mensajes
dirigidos a su persona y marcarlos como leídos. Incluye los avisos de faltas recurrentes del tutor y Dirección,
además de los avisos de biblioteca de sus prestatarios. Los avisos internos se publican en ese centro;
su estado de entrega no representa un envío por correo. La generación mensual de faltas recurrentes
coordina solicitudes simultáneas para evitar duplicados por inscripción y período.

El listado y el detalle de préstamos muestran **Vencido** cuando la hora de devolución prevista ya pasó
y quedan ejemplares pendientes. Ese mismo criterio se utiliza al filtrar, también con devoluciones parciales.

## Pruebas

```powershell
dotnet test SistemaDeGestionEscolar.slnx
```

Sin más configuración se ejecutan las pruebas que no necesitan base de datos. Para incluir las de SQL Server
(crean y borran una base temporal `PanitasTests_*`, nunca tocan `GestionEscolar3Grupos`):

```powershell
$env:PANITAS_SQL_SCRIPT = "$PWD\database\01_GestionEscolar_3Grupos_SQLServer.sql"; $env:PANITAS_TEST_SQL_SERVER = "localhost"; dotnet test SistemaDeGestionEscolar.slnx
```

## Documentación

- `docs/CU09.md` y `docs/GrupoEstrella/` — documentación de los grupos.
- `SistemaDeGestionEscolar/Modulos/*/README.md` — notas de cada módulo de Panitas.
