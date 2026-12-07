# Sistema de Gestion Escolar - Grupo Panitas

## Documentacion de Alan Herbas

# SistemaDeGestionEscolar-Panitas-LaIsla-Estrella

Soluci├│n compartida en ASP.NET Core Razor Pages, C# y .NET 10.

Abrir `SistemaDeGestionEscolar.slnx` en Visual Studio y seleccionar `SistemaDeGestionEscolar` como proyecto de inicio. El perfil `https` utiliza `https://localhost:7107`. La portada incluye accesos al cat├ílogo de materias, cursos y paralelos.

```powershell
dotnet restore SistemaDeGestionEscolar.slnx
dotnet build SistemaDeGestionEscolar.slnx --configuration Release
dotnet run --project SistemaDeGestionEscolar --launch-profile https
```

El cat├ílogo CU01/CU02 consulta la base institucional SQL Server `GestionEscolar3Grupos`. En desarrollo utiliza LocalDB; para otra instancia, configurar `ConnectionStrings__GestionEscolar`. La aplicaci├│n no crea ni modifica el esquema al iniciar. Las operaciones del cat├ílogo requieren sesi├│n con rol `Director`.

La documentaci├│n de rutas, estructura, reglas de negocio, autenticaci├│n y pruebas se encuentra en [el m├│dulo de cat├ílogo acad├®mico](SistemaDeGestionEscolar/Modulos/CatalogoAcademico/README.md).

```powershell
dotnet test SistemaDeGestionEscolar.slnx --configuration Release
```

Las pruebas que necesitan el script institucional o navegador requieren configuraci├│n adicional descrita en la documentaci├│n del m├│dulo. Los estilos compilados y las fuentes se incluyen en el repositorio; Node se utiliza ├║nicamente para regenerarlos con `npm ci` y `npm run build:css`.


---

## Documentacion de Rodolfo Jimenez

# SistemaDeGestionEscolar-Panitas-LaIsla-Estrella

## Grupo Panitas ┬À Rodolfo Jim├®nez ÔÇö CU07 y CU08

M├│dulo 2 (Gesti├│n de inscripciones), rama `GrupoPanitas_RodolfoJimenez`. Aplicaci├│n ASP.NET Core Razor Pages (.NET 10) sobre SQL Server.

| Caso de uso | Pantallas (Stitch) | Ruta |
| --- | --- | --- |
| CU07 Anular / cancelar inscripci├│n | Lista de inscripciones ┬À INS-CU07-P25 | `/Inscripciones` ┬À `/Inscripciones/Anular/{id}` |
| CU08 Registrar retiro de estudiante | INS-CU08-P27 historial ┬À INS-CU08-P26 formulario | `/Retiros` ┬À `/Retiros/Registrar` ┬À `/Retiros/Detalle/{id}` |

### Base de datos

1. Ejecutar `database/01_GestionEscolar_3Grupos_SQLServer.sql` (crea `GestionEscolar3Grupos` con las tablas de los 3 grupos, vistas y los procedimientos `sp_AnularInscripcion` y `sp_RegistrarRetiro`). **Atenci├│n:** si la base ya existe, el script la elimina y la vuelve a crear.
2. Ejecutar `database/02_DatosPrueba_CU07_CU08.sql`: agrega inscripciones de la gesti├│n 2027 (sus clases inician el 01/02/2027), que son las ├║nicas que se pueden anular hoy, e historial de comportamiento para probar el retiro.

Desde la terminal (la opci├│n `-I` es necesaria por los ├¡ndices filtrados):

```powershell
sqlcmd -S localhost -E -C -I -f 65001 -i database/01_GestionEscolar_3Grupos_SQLServer.sql
sqlcmd -S localhost -E -C -I -f 65001 -i database/02_DatosPrueba_CU07_CU08.sql
```

En SSMS basta con abrir y ejecutar cada script.

### Ejecutar

La cadena de conexi├│n est├í en `SistemaDeGestionEscolar/appsettings.json` (`ConnectionStrings:GestionEscolar`): instancia `localhost` con autenticaci├│n de Windows. Para otra instancia, cambiar `Server=` o definir la variable `ConnectionStrings__GestionEscolar`.

```powershell
dotnet run --project SistemaDeGestionEscolar --launch-profile http
```

Abrir `http://localhost:5206`.

### Estructura (seg├║n el diagrama de clases)

- `Models/` ÔÇö `Estudiante`, `GestionAcademica`, `Inscripcion`, `Retiro`, `Nota`, `Comportamiento` y las enumeraciones.
- `Controllers/` ÔÇö ┬½control┬╗ `InscripcionesController` (CU07) y `RetirosController` (CU08): reglas del caso de uso.
- `Data/` ÔÇö acceso a SQL Server con ADO.NET (`Microsoft.Data.SqlClient`), consultas parametrizadas y los procedimientos almacenados.
- `Pages/Inscripciones` y `Pages/Retiros` ÔÇö vistas `IndexInscripcionesView`, `AnularInscripcionView`, `IndexRetirosView`, `RegistrarRetiroView`.

### Reglas implementadas

- **CU07:** solo se anula una inscripci├│n Pendiente o Activa y antes de la fecha de inicio de clases de su gesti├│n (si no, se indica usar Registrar retiro). Exige causal, detalle y confirmaci├│n; guarda motivo y fecha de anulaci├│n, libera el cupo y registra la auditor├¡a.
- **CU08:** solo se retira a un estudiante con inscripci├│n Activa. Diferencia retiro definitivo y traslado (el traslado exige la unidad educativa de destino). Pide confirmaci├│n, conserva las notas, elimina el historial de comportamiento, cambia el estado del estudiante (Retirado / Trasladado) y de la inscripci├│n (Retirada), emite la constancia `RET-xxxxx` y registra la auditor├¡a, todo en una transacci├│n.
- El inicio de sesi├│n pertenece al m├│dulo de Seguridad: mientras no exista, el usuario que opera se toma de `Sesion:IdUsuario` en `appsettings.json` (1 = Directora General en los datos de prueba).

