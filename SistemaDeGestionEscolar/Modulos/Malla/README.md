# Mallas curriculares — CU03 y CU04

Razor Pages dentro del proyecto compartido `SistemaDeGestionEscolar`. CU03 asigna y retira materias; CU04 consulta la malla de una gestión, curso y paralelo.

## Persistencia compartida

El DbContext utiliza `ConnectionStrings:GestionEscolar`, igual que el catálogo y las inscripciones. Consume el esquema institucional existente y no crea tablas ni bases al iniciar. Para otra instancia de SQL Server, configurar `ConnectionStrings__GestionEscolar`.

- `Materia.Estado` se obtiene de `Materia.activo`; la carga horaria se conserva al crear un detalle de malla.
- El curso se obtiene desde `Paralelo.idCurso`; el turno y la letra identifican al paralelo.
- `MallaCurricular` se identifica por gestión y paralelo. Sus estados son Borrador, Vigente y Cerrada.
- `AsignacionMateria` representa `DetalleMalla`; usa `idDetalleMalla`, `horasSemanales`, `fechaAsignacion` y `activo`.
- La gestión permite edición en estados Planificada y EnCurso. Las mallas cerradas se consultan sin modificar.

Las asignaciones se confirman en una transacción serializable. Quitar una materia desactiva su detalle; volver a asignarla reutiliza la fila. Se valida que el paralelo pertenezca al curso y que el curso, paralelo y materias nuevos estén activos. Al cambiar el curso, el filtro recarga únicamente sus paralelos.

## Rutas y verificación

- `/MallaCurricular/Asignar`: selección del contexto y confirmación de materias.
- `/MallaCurricular/Consultar`: consulta de materias y fechas de asignación.
- `SQL/02_Verificar.sql`: consultas de comprobación de la BD institucional; no altera datos.

Las pruebas de integración crean una materia desde el catálogo, la asignan mediante la página de CU03, la consultan en CU04 y verifican su baja y reactivación en `DetalleMalla`. También comprueban la coherencia curso/paralelo y el uso de una sola conexión compartida.