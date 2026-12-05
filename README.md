# SistemaDeGestionEscolar-Panitas-LaIsla-Estrella

## La Isla — módulo de calificaciones, tareas y asistencia (proyecto `Sistema`)

ASP.NET Core Razor Pages (.NET 10) + EF Core sobre la base `GestionEscolar3Grupos` (script del equipo, sin migraciones).

Para ejecutar:
1. Ejecutar el script SQL de la base en SSMS.
2. Revisar `ConnectionStrings:GestionEscolar` en `Sistema/appsettings.json` (por defecto `Server=localhost`, autenticación de Windows; con SQL Express usar `Server=.\SQLEXPRESS`).
3. `dotnet run --project Sistema` y entrar a `/Acceso` para elegir con qué usuario trabajar (Seguridad es simulado).

Para probar con los datos de ejemplo (gestión 2026, clases de lunes a jueves) se puede fijar la hora del sistema con `Reloj:FechaHoraSimulada`, por ejemplo `2026-11-30T08:00:00`.

Casos de uso implementados por Aaron: UC2 Modificar calificación, UC3 Asignar tarea, UC6 Registrar asistencia, UC7 Justificar inasistencia o atraso, y la bandeja de autorizaciones del Director. UC12 tiene una implementación provisional (`INotificadorFaltasRecurrentes`) que reemplaza Santi.
