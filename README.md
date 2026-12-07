# SistemaDeGestionEscolar-Panitas-LaIsla-Estrella

Solución compartida en ASP.NET Core Razor Pages, C# y .NET 10.

Abrir `SistemaDeGestionEscolar.slnx` en Visual Studio y seleccionar `SistemaDeGestionEscolar` como proyecto de inicio. El perfil `https` utiliza `https://localhost:7107`. La portada incluye accesos al catálogo de materias, cursos y paralelos.

```powershell
dotnet restore SistemaDeGestionEscolar.slnx
dotnet build SistemaDeGestionEscolar.slnx --configuration Release
dotnet run --project SistemaDeGestionEscolar --launch-profile https
```

El catálogo CU01/CU02 consulta la base institucional SQL Server `GestionEscolar3Grupos`. En desarrollo utiliza LocalDB; para otra instancia, configurar `ConnectionStrings__GestionEscolar`. La aplicación no crea ni modifica el esquema al iniciar. Las operaciones del catálogo requieren sesión con rol `Director`.

La documentación de rutas, estructura, reglas de negocio, autenticación y pruebas se encuentra en [el módulo de catálogo académico](SistemaDeGestionEscolar/Modulos/CatalogoAcademico/README.md).

```powershell
dotnet test SistemaDeGestionEscolar.slnx --configuration Release
```

Las pruebas que necesitan el script institucional o navegador requieren configuración adicional descrita en la documentación del módulo. Los estilos compilados y las fuentes se incluyen en el repositorio; Node se utiliza únicamente para regenerarlos con `npm ci` y `npm run build:css`.
