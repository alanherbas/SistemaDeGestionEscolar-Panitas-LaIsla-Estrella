# CU09 · Consultar Estudiantes Inscritos — Contexto de desarrollo

- **Responsable:** César Aliaga (Club Panitas)
- **Módulo:** 2 — Gestión de inscripciones
- **Rama:** `GrupoPanitas_CesarAliaga` (creada a partir de `main` en `8d15adf`, Merge PR #8)
- **Última actualización:** 07/12/2026

## Decisiones técnicas

| Tema | Decisión | Fuente |
|---|---|---|
| Actor | **Directora General** → rol `Director`, política `Politicas.Director` | Diagrama de casos de uso del *Análisis de Requerimientos - Panitas* |
| Ubicación | `Pages/Director/EstudiantesInscritos.cshtml` (hereda la política de la carpeta `/Director`) | Evita conflicto con `Pages/Inscripciones/` de CU05–CU08 (ramas de Cristhian y Rodolfo) |
| Datos | Vista `vw_EstudiantesInscritos` mapeada con `HasNoKey().ToView(...)` | Script `01_GestionEscolar_3Grupos_SQLServer.sql` (en la rama de Rodolfo, carpeta `database/`) |
| Columnas | La regla `UsarNombresDeColumnaCamelCase` resuelve todas las columnas sin configuración extra | `GestionEscolarContext` |
| Estado por defecto | `Activa`; filtro opcional Pendiente / Retirada / Anulada / Todos | El documento no lo define; "inscrito" = inscripción vigente |
| Filtros oficiales | Gestión (obligatoria), curso y paralelo (`cmbFiltroGestion`, `cmbFiltroCurso`, `cmbFiltroParalelo`) + botón Buscar | Documento, VistaConsultaEstudiantes |
| Mejoras | Búsqueda por nombre, apellido, CI o RUDE; resumen por estado; paginación de 25 filas | Propuesta + diseño Stitch p21 |
| Coherencia curso–paralelo | Los paralelos se cargan según el curso; el servidor rechaza un paralelo de otro curso | — |
| Rendimiento | `AsNoTracking`, filtros en SQL (`WHERE`, `LIKE`, `GROUP BY`, `OFFSET/FETCH`), `CancellationToken` | — |
| Diseño | Estructura de la pantalla p21 de Stitch con los tokens de `site.css`/`academico.css`; CSS propio en `wwwroot/css/estudiantes-inscritos.css` | Regla: no romper la consistencia visual |

Partes del diseño p21 que no se implementaron:

- Filtro «Nivel»: lo reemplazan gestión, curso y paralelo, que son los filtros del documento.
- Columna «Tutor»: no está en la vista.
- Botón «Inscribir»: corresponde a CU05, de otro actor.
- Enlaces «Ver detalle» y «Constancia»: son páginas de CU05/CU06 que todavía no están en `main`.

## Archivos

| Acción | Archivo |
|---|---|
| Nuevo | `SistemaDeGestionEscolar/Datos/Entidades/EstudianteInscrito.cs` |
| Nuevo | `SistemaDeGestionEscolar/Servicios/Consultas/ConsultaEstudiantesInscritosService.cs` |
| Nuevo | `SistemaDeGestionEscolar/Pages/Director/EstudiantesInscritos.cshtml` |
| Nuevo | `SistemaDeGestionEscolar/Pages/Director/EstudiantesInscritos.cshtml.cs` |
| Nuevo | `SistemaDeGestionEscolar/wwwroot/css/estudiantes-inscritos.css` |
| Nuevo | `docs/CU09-ContextoDesarrollo.md` |
| +2 líneas | `SistemaDeGestionEscolar/Datos/GestionEscolarContext.cs` (DbSet + mapeo de la vista) |
| +3 líneas | `SistemaDeGestionEscolar/Program.cs` (registro del servicio) |
| +1 línea | `SistemaDeGestionEscolar/Pages/Shared/_LayoutAcademico.cshtml` (enlace en el menú del Director) |

No se modificaron `Politicas.cs`, `UsuarioActual.cs`, `appsettings*.json`, el `.csproj` ni ningún módulo de otros compañeros. No se agregaron paquetes NuGet ni migraciones.

## Estado por etapa

- [x] 1. Auditoría
- [x] 2. Requerimientos y diseño
- [x] 3. Modelo de datos
- [x] 4. Servicio
- [x] 5. Razor Page (adaptada al diseño p21)
- [x] 6. Navegación y autorización
- [ ] 7. Compilación (`dotnet build` en la PC de César: no hay .NET en el entorno donde se escribió el código)
- [ ] 8. Pruebas funcionales (requieren SQL Server y navegador)
- [ ] 9. Revisión final, commit y push a `GrupoPanitas_CesarAliaga`

## Pruebas funcionales pendientes

1. Iniciar sesión en `/Acceso` como el usuario Director (`mquiroga` en los datos de prueba) → aparece «Estudiantes inscritos» en el menú.
2. Iniciar sesión como Secretario (`jmamani`) y abrir `/Director/EstudiantesInscritos` → redirección a `/Acceso/Denegado`.
3. La gestión en curso aparece seleccionada; los cursos se listan; al elegir un curso se cargan solo sus paralelos.
4. Buscar con cada filtro por separado y combinados.
5. Buscar por apellido, nombre completo, CI y código RUDE.
6. Combinación sin resultados → mensaje informativo.
7. Botón Limpiar → filtros por defecto.
8. Estados: Activas (por defecto), Pendientes, Retiradas, Anuladas, Todos; comprobar que los indicadores coinciden.
9. Parámetros inválidos en la URL (`?Gestion=abc`, `?Curso=1&Paralelo=<paralelo de otro curso>&Buscar=true`, `?Estado=X&Buscar=true`) → mensaje de error, sin excepción.
10. Detener SQL Server → mensaje «No se pudo consultar la base de datos…».
11. Más de 25 resultados → paginación Anterior/Siguiente que conserva los filtros.
12. Confirmar que la vista existe en la base: `SELECT TOP (5) * FROM vw_EstudiantesInscritos;`

## Riesgos de integración detectados (no forman parte de CU09)

- Las ramas de Rodolfo (`GrupoPanitas_RodolfoJimenez`) y de Cristhian (`GrupoPanitas_CristhianBullain`) crean archivos en `Pages/Inscripciones/`, y ambas pueden chocar entre sí.
- La rama de Rodolfo agrega un segundo `UsuarioActual` (namespace `SistemaDeGestionEscolar.Data`) y modifica `_Layout`, `Program.cs` y `README.md`.
- `GrupoEstrella_Main` modifica mucho `GestionEscolarContext.cs` y `Program.cs`. Los cambios de CU09 en esos archivos son de pocas líneas para facilitar el merge.
- El script SQL oficial todavía no está en `main`.
