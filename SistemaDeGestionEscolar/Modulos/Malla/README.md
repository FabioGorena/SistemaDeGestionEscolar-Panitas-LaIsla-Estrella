# Panitas: CU03 y CU04 — Fabrizio Mendoza

Migración a ASP.NET Core Razor Pages (.NET 10) dentro del proyecto oficial `SistemaDeGestionEscolar`.

- CU03: `/MallaCurricular/Asignar` (GET y POST ConfirmarAsignacion).
- CU04: `/MallaCurricular/Consultar` (GET).
- Los modelos, consultas y DbContext se encuentran en `Modulos/Malla`.
- Las pantallas usan un layout y recursos CSS/JS propios para no modificar los estilos de otros módulos.
- El proyecto usa EF Core SQL Server 10.0.14 y la corrección de Pkcs 9.0.21.

## Ejecución local

Desde la raíz del repositorio:

```powershell
dotnet restore SistemaDeGestionEscolar.slnx
dotnet build SistemaDeGestionEscolar.slnx -c Release
dotnet run --project .\SistemaDeGestionEscolar --no-launch-profile --urls http://localhost:5083
```

Abrir `http://localhost:5083/MallaCurricular/Asignar` y `/MallaCurricular/Consultar`.

La conexión `MallaCurricularDemo` usa la base independiente `PanitasMallaFabrizioDB` existente. No se crea ni modifica el esquema al arrancar por defecto. Para una instalación de demostración nueva, habilitar expresamente la inicialización **solo de esa BD** antes de ejecutar:

```powershell
$env:MallaCurricular__InicializarDemo = 'true'
dotnet run --project .\SistemaDeGestionEscolar --no-launch-profile --urls http://localhost:5083
```

Después eliminar la variable con `Remove-Item Env:MallaCurricular__InicializarDemo`. Puede configurarse otra instancia local mediante `ConnectionStrings__MallaCurricularDemo`.

## Pruebas

Seleccionar gestión 2026, primero de secundaria, paralelo A; asignar o quitar una materia, confirmar, recargar y comprobar la misma selección en CU04. Consultar la gestión 2025 y confirmar que no admite edición. Verificar en SQL Server con `Modulos/Malla/SQL/02_Verificar.sql`.

## Integración institucional pendiente

Los seis modelos corresponden a la especificación individual. No están adaptados aún al esquema institucional `GestionEscolar3Grupos` ni al módulo compartido de autenticación. No ejecutar los scripts de demostración sobre la BD institucional. La migración de arquitectura no presupone que los esquemas sean compatibles.
