# SistemaDeGestionEscolar-Panitas-LaIsla-Estrella

## Ejecutar el módulo La Isla

1. Abra `SistemaDeGestionEscolar.slnx` en Visual Studio con el SDK de .NET 10.
2. Prepare la base `GestionEscolar3Grupos` en SQL Server con el script del equipo. EF Core usa el esquema existente.
3. Revise `ConnectionStrings:GestionEscolar` en `SistemaDeGestionEscolar/appsettings.json`. La configuración inicial usa SQL Server en `localhost` con autenticación de Windows. Para SQL Express, puede usar `Server=.\\SQLEXPRESS` en el JSON.
4. Ejecute el proyecto con uno de los perfiles de Visual Studio y abra `/Acceso`. El selector de usuarios simula el inicio de sesión y está habilitado en el entorno `Development`.

También puede ejecutar `dotnet run --project SistemaDeGestionEscolar`. Para probar con los datos de ejemplo de la gestión 2026, puede fijar `Reloj:FechaHoraSimulada` en `2026-11-30T08:00:00`. Los adjuntos se guardan en `App_Data/archivos` dentro del proyecto, según `Archivos:RutaBase`.

El profesor publica y califica tareas desde **Tareas** (UC3 y UC4). El estudiante consulta sus tareas, horario y calificaciones publicadas (UC5 y UC8). El tutor consulta las calificaciones publicadas y la asistencia de sus estudiantes vinculados (UC8).

El módulo incluye modificación de calificaciones (UC2), registro de asistencia (UC6), justificación de faltas y atrasos (UC7), solicitudes del profesor y bandeja de autorizaciones del director. La notificación de faltas recurrentes (UC12) conserva la implementación provisional.

## Pruebas de UC3, UC4, UC5 y UC8

Con Node.js, .NET 10, `sqlcmd` y LocalDB, indique la ubicación del script SQL del equipo y ejecute las pruebas desde la raíz del repositorio. Las pruebas crean una base temporal con datos ficticios.

```powershell
$env:LA_ISLA_SQL = 'C:\ruta\GestionEscolar_3Grupos_SQLServer.sql'
node --test tests/LaIsla.integration.test.mjs
```

Para incluir la prueba móvil, configure también `LA_ISLA_PLAYWRIGHT` con la ruta a `playwright-core/index.mjs` y use Microsoft Edge.
