# Gestión Escolar — Panitas / Fabrizio Mendoza

Proyecto individual de demostración: CU03 Asignar Materias a Cursos y CU04 Consultar Malla Curricular. No incluye otros módulos del grupo. Implementado con ASP.NET Core MVC, vistas Razor `.cshtml`, EF Core 10.0.14 y SQL Server. No es Razor Pages con PageModel: las vistas Razor están manejadas por controladores MVC.

## Requisitos
- Windows con SDK .NET 10 (`dotnet --list-sdks`).
- SQL Server local iniciado, instancia predeterminada `localhost`, y autenticación Windows con permiso para crear una base de datos.
- Visual Studio Code (opcional), SQL Server Management Studio (opcional).

## Ejecutar desde PowerShell
Extrae el ZIP. Abre PowerShell en la carpeta `PanitasMalla` (donde está `PanitasMalla.csproj`).

```powershell
dotnet --list-sdks
dotnet restore
dotnet build
dotnet run
```

Abre http://localhost:5083. La primera ejecución crea la BD independiente `PanitasMallaFabrizioDB` con seis tablas y datos ficticios. No debes crear la BD manualmente. Si prefieres crear la estructura en SSMS, ejecuta `SQL/01_CrearBase.sql` antes de iniciar la aplicación. Si el puerto 5083 está ocupado, utiliza otro con `dotnet run --no-launch-profile --urls http://localhost:5084`.

Si tienes SQL Server Express o LocalDB, cambia la conexión para la sesión de PowerShell (no edites archivos):

```powershell
# SQL Express (solo si esa es tu instancia):
$env:ConnectionStrings__DefaultConnection = 'Server=localhost\SQLEXPRESS;Database=PanitasMallaFabrizioDB;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run
```

```powershell
# LocalDB (alternativa, solo si está instalado):
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=PanitasMallaFabrizioDB;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run
```

El comando `Remove-Item Env:ConnectionStrings__DefaultConnection` restaura el uso de appsettings.json en esa sesión.

## Prueba CU03
1. En Asignar materias, selecciona gestión 2026, 1.º de Secundaria y paralelo A; pulsa Cargar materias.
2. Aparecen 3 materias asignadas de ejemplo y 5 disponibles. Marca Inglés y pulsa Asignar.
3. Marca una materia asignada y pulsa Quitar, si quieres probar la baja. Estos cambios todavía no se guardan.
4. Pulsa Confirmar asignación y acepta el mensaje. Verifica la notificación de éxito.
5. Recarga: la lista permanece guardada en SQL Server.
6. Selecciona 2026, 2.º de Secundaria, B: permite crear una malla nueva al asignar y confirmar al menos una materia.
7. Selecciona 2025: permite filtrar, pero no editar porque la gestión está cerrada.

## Prueba CU04
1. Pulsa Consultar malla.
2. Selecciona los mismos filtros del CU03 y pulsa Buscar malla.
3. Verifica que aparecen exactamente las asignaciones guardadas, la fecha y el estado de la materia.
4. Prueba una combinación no registrada: debe indicar que no existe una malla activa.
5. En SSMS, ejecuta `SQL/02_Verificar.sql` para comprobar persistencia, incluidas las asignaciones desactivadas.

## Correspondencia con el UML
- `Models/Entidades.cs`: los seis modelos solicitados, con propiedades de navegación de EF Core. Se utiliza PascalCase de C#.
- `Data/EscolarContext.cs`: claves, relaciones y restricciones para evitar duplicados de mallas y asignaciones.
- `Controllers/ControlAsignacionMaterias.cs`: GET para cargar los filtros/listas, POST ConfirmarAsignacion para persistir. Asignar y Quitar son acciones de la vista (JavaScript) hasta confirmar.
- `Controllers/ControlConsultaMallas.cs`: GET de consulta.
- `Data/ConsultasMalla.cs`: búsqueda de la malla, filtros, materias disponibles y asignadas reutilizadas en ambos controladores.
- `Views/ControlAsignacionMaterias/AsignacionMateriasView.cshtml`: CU03.
- `Views/ControlConsultaMallas/VistaConsultarMalla.cshtml`: CU04.
- `Views/Shared`: navegación y filtros comunes.
- `wwwroot/css/site.css`: diseño responsivo, sin dependencias externas.
- `wwwroot/js/asignacion.js`: mover materias, contadores, confirmación y cambios pendientes.

## Decisiones y límites
- La apariencia es provisional: el enlace de Stitch no permitió inspeccionar las pantallas originales. Se diseñó una interfaz administrativa escolar propia, no una copia exacta.
- Paralelo conserva exactamente los campos solicitados; se trata como catálogo compartido (A/B). No se agregó IdCurso a Paralelo. Para la integración del grupo, acordar esa relación y adaptar el contexto al esquema común.
- Quitar desactiva la asignación en vez de borrar su registro. Reactivar una asignación actualiza su fecha. La consulta muestra asignaciones activas. La fecha se guarda en UTC.
- Se restringe la edición de gestiones cerradas/mallas inactivas; no se implementa seguridad de usuarios ni roles, pues solo se solicitó CU03/CU04. No desplegar públicamente sin autenticación y autorización. La conexión de demostración usa confianza en certificado local.
- `EnsureCreated` es para una base nueva de demostración, no para migrar la BD compartida. No apuntar a la base del grupo sin una integración explícita.
- El entorno de generación no tiene SDK .NET ni SQL Server: no se ejecutó dotnet build/run ni se hicieron pruebas de persistencia reales. Los pasos anteriores son pruebas que deben ejecutarse localmente.
