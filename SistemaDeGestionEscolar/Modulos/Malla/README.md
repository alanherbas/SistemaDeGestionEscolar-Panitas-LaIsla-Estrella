# Panitas: CU03 y CU04 — Fabrizio Mendoza

Migración a ASP.NET Core Razor Pages (.NET 10) dentro del proyecto oficial `SistemaDeGestionEscolar`.

- CU03: `/MallaCurricular/Asignar` (GET y POST ConfirmarAsignacion).
- CU04: `/MallaCurricular/Consultar` (GET).
- Los modelos, consultas y DbContext se encuentran en `Modulos/Malla`.
- Las pantallas usan un layout y recursos CSS/JS propios para no modificar los estilos de otros módulos.
- El proyecto usa EF Core SQL Server 10.0.15 (la versión común de la integración).

## En la integración de los 3 grupos

- `EscolarContext` trabaja sobre la base común `GestionEscolar3Grupos` (`ConnectionStrings:GestionEscolar`).
  Ya no existen la base `PanitasMallaFabrizioDB`, la cadena `MallaCurricularDemo`, `DatosDemo` ni los scripts `SQL/`.
- Las entidades se mapearon al esquema real: `AsignacionMateria` es la tabla `DetalleMalla`, el curso de una malla
  se obtiene de su paralelo (`Paralelo.IdCurso`) y los estados son texto (`Vigente`, `Cerrada`).
- Acceso: política `MallaCurricular` (Director y Subdirector). El layout `_LayoutMalla` muestra el menú integrado.

## Ejecución y prueba

Siga el `README.md` de la raíz del repositorio. Con la sesión de Director abra `/MallaCurricular/Asignar`:
gestión 2026, un curso y su paralelo; asigne o quite una materia, confirme y compruebe el cambio en
`/MallaCurricular/Consultar`. Una gestión cerrada no admite edición.
