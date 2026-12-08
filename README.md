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

Desde la raíz del repositorio. El script 01 **borra y vuelve a crear** `GestionEscolar3Grupos` con el esquema y los
datos de prueba de los tres grupos; el 02 agrega los casos de prueba de CU07/CU08.

```powershell
sqlcmd -S localhost -E -I -f 65001 -i database\01_GestionEscolar_3Grupos_SQLServer.sql
```

```powershell
sqlcmd -S localhost -E -I -f 65001 -d GestionEscolar3Grupos -i database\02_DatosPrueba_CU07_CU08.sql
```

`-I` activa `QUOTED_IDENTIFIER` (necesario para los índices filtrados) y `-f 65001` lee los scripts en UTF-8.

## 2. Ejecutar

```powershell
dotnet run --project SistemaDeGestionEscolar
```

O abra `SistemaDeGestionEscolar.slnx` en Visual Studio y ejecute el perfil `http`. La aplicación pide iniciar sesión.

Para probar con las fechas de los datos de ejemplo puede fijar `Reloj:FechaHoraSimulada` (por ejemplo
`2026-11-30T08:00:00`). Los adjuntos se guardan en `App_Data/archivos` (`Archivos:RutaBase`).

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
| `jmamani` | Secretario | Registrar/buscar/modificar inscripciones y retiros (CU05, CU06, CU08), boletas |
| `drojas` | Administrativo | Registrar/buscar/modificar inscripciones y retiros (CU05, CU06, CU08) |
| `lfernandez`, `rgutierrez`, `psuarez` | Docente | Calificaciones, tareas, asistencia, justificaciones, reportes, solicitudes; catálogo y préstamos personales de biblioteca |
| `cvargas` | Bibliotecario | Biblioteca completa: inventario, solicitudes, préstamos, devoluciones, historial, estadísticas, multas, alertas |
| `rperez` | Tutor | Calificaciones y asistencia del estudiante a su cargo |
| `vperez` | Estudiante | Calificaciones, tareas y horario; catálogo, solicitudes y préstamos de biblioteca |

La anulación de inscripciones (CU07) es exclusiva de Director/Subdirector. El menú lateral muestra a cada usuario
solo lo que su rol puede abrir.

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
