# SistemaDeGestionEscolar-Panitas-LaIsla-Estrella

## Ejecutar el módulo La Isla

1. Abra `SistemaDeGestionEscolar.slnx` en Visual Studio con el SDK de .NET 10.
2. Prepare la base `GestionEscolar3Grupos` en SQL Server con el script del equipo. EF Core usa el esquema existente.
3. Revise `ConnectionStrings:GestionEscolar` en `SistemaDeGestionEscolar/appsettings.json`. La configuración inicial usa SQL Server en `localhost` con autenticación de Windows. Para SQL Express, puede usar `Server=.\\SQLEXPRESS` en el JSON.
4. Ejecute el proyecto con uno de los perfiles de Visual Studio y abra `/Acceso`. El selector de usuarios simula el inicio de sesión y está habilitado en el entorno `Development`.

También puede ejecutar `dotnet run --project SistemaDeGestionEscolar`. Para probar con los datos de ejemplo de la gestión 2026, puede fijar `Reloj:FechaHoraSimulada` en `2026-11-30T08:00:00`. Los adjuntos se guardan en `App_Data/archivos` dentro del proyecto, según `Archivos:RutaBase`.

El módulo incluye modificación de calificaciones (UC2), publicación y gestión de tareas (UC3), registro de asistencia (UC6), justificación de faltas y atrasos (UC7), solicitudes del profesor y bandeja de autorizaciones del director.

## Faltas y atrasos recurrentes

- En **Faltas y atrasos recurrentes** (UC11), el Director filtra por periodo, nivel, curso y umbral. El umbral se aplica por separado a las faltas y a los atrasos sin justificar. Al seleccionar un estudiante se abre su historial cronológico.
- En **Alertas de asistencia** (UC12), el Director y el tutor ven los avisos que les corresponden desde su propia sesión. Se generan en segundo plano al superar `maxFaltasMes` o `maxAtrasosMes` en el mes de la clase registrada. Se genera un aviso por inscripción, mes, tipo de incidencia y destinatario. Los avisos familiares se dirigen a los contactos principales activos del estudiante o, si no hay ninguno, a sus tutores legales activos.

En la simulación, las alertas se entregan dentro de la aplicación por el canal `Sistema`. UC12 usa la tabla `Notificacion` del script SQL como cola persistente. La aplicación procesa las evaluaciones pendientes y vuelve a intentarlas si ocurre un fallo.
