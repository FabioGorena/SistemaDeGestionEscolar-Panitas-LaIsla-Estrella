# SistemaDeGestionEscolar-Panitas-LaIsla-Estrella

## Ejecutar el módulo La Isla

1. Abra `SistemaDeGestionEscolar.slnx` en Visual Studio con el SDK de .NET 10.
2. Prepare la base `GestionEscolar3Grupos` en SQL Server con el script del equipo. EF Core usa el esquema existente.
3. Revise `ConnectionStrings:GestionEscolar` en `SistemaDeGestionEscolar/appsettings.json`. La configuración inicial usa SQL Server en `localhost` con autenticación de Windows. Para SQL Express, puede usar `Server=.\\SQLEXPRESS` en el JSON.
4. Ejecute el proyecto con uno de los perfiles de Visual Studio y abra `/Acceso`. El selector de usuarios simula el inicio de sesión y está habilitado en el entorno `Development`.

También puede ejecutar `dotnet run --project SistemaDeGestionEscolar`. Para probar con los datos de ejemplo de la gestión 2026, puede fijar `Reloj:FechaHoraSimulada` en `2026-11-30T08:00:00`. Los adjuntos se guardan en `App_Data/archivos` dentro del proyecto, según `Archivos:RutaBase`.

El módulo incluye modificación de calificaciones (UC2), publicación y gestión de tareas (UC3), registro de asistencia (UC6), justificación de faltas y atrasos (UC7), solicitudes del profesor y bandeja de autorizaciones del director. La notificación de faltas recurrentes (UC12) conserva la implementación provisional.
