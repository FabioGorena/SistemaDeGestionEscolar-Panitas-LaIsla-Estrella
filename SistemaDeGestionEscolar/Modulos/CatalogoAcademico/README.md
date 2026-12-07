# Gestión escolar — catálogo académico

Gestión de materias, cursos y paralelos (CU01 y CU02). Aplicación ASP.NET Core Razor Pages en C# y .NET 10, con pantallas, endpoints JSON y persistencia sobre SQL Server.

## Abrir y ejecutar

1. Instalar el SDK .NET 10 y SQL Server o SQL Server Express LocalDB. Usar una versión de Visual Studio compatible con .NET 10 y la carga de trabajo ASP.NET y desarrollo web.
2. Abrir `SistemaDeGestionEscolar.slnx`. Seleccionar `SistemaDeGestionEscolar` como proyecto de inicio.
3. Disponer de la base institucional `GestionEscolar3Grupos`. La aplicación consume su esquema existente; no ejecuta migraciones, ni crea o elimina bases al arrancar.
4. En desarrollo, la conexión predeterminada utiliza LocalDB con autenticación integrada de Windows. Para otra instancia, configurar `ConnectionStrings:GestionEscolar` mediante configuración local de ASP.NET Core o la variable `ConnectionStrings__GestionEscolar`.
5. Ejecutar el perfil `https` del proyecto `SistemaDeGestionEscolar`. La raíz mantiene la portada de la base compartida y muestra accesos al catálogo. Las pantallas requieren una sesión de Director emitida por el módulo de seguridad. El servicio de proceso está en `https://localhost:7107/health`; no comprueba la disponibilidad de SQL Server.

```powershell
dotnet restore SistemaDeGestionEscolar.slnx
dotnet build SistemaDeGestionEscolar.slnx --configuration Release
dotnet run --project SistemaDeGestionEscolar --launch-profile https
```

El certificado HTTPS local se puede preparar con `dotnet dev-certs https --trust`. Las cookies de sesión y antifalsificación requieren HTTPS.

## Estructura e integración

El catálogo forma parte del único proyecto web `SistemaDeGestionEscolar`, sobre la base Razor Pages de la solución compartida. No requiere controladores MVC, otro host web ni proyectos de dominio externos.

| Carpeta | Responsabilidad |
| --- | --- |
| `Modulos/CatalogoAcademico/Models` | Contratos y errores funcionales |
| `Modulos/CatalogoAcademico/Services` | Reglas, normalización y validación |
| `Modulos/CatalogoAcademico/Data` | Consultas SQL parametrizadas y escrituras transaccionales |
| `Modulos/CatalogoAcademico/Api` | Endpoints JSON y tratamiento de errores |
| `Pages/Academico` | Razor Pages, PageModel y layout exclusivo del catálogo |
| `wwwroot/catalogo` | Estilos, scripts y fuentes locales del catálogo |
| `tests/SistemaDeGestionEscolar.CatalogoAcademico.Tests` | Pruebas de negocio, seguridad, SQL y navegador |

Las rutas de carpeta son relativas al proyecto web, salvo `tests`, que está en la raíz de la solución. Los PageModel y la API reutilizan `CatalogoAcademicoService` por inyección de dependencias. Las páginas conservan la protección antifalsificación de Razor Pages.

El registro del módulo está concentrado en `ModuloCatalogoAcademico.cs`. `Program.cs` añade tres llamadas a la base: `AddCatalogoAcademico`, `UseCatalogoAcademico` antes de `UseAuthorization`, y `MapCatalogoAcademicoModulo`. Se mantienen `MapStaticAssets` y `MapRazorPages().WithStaticAssets()` de la plantilla oficial. La clase parcial pública `Program` permite levantar la aplicación real desde las pruebas.

El layout global permanece disponible para los demás módulos. `Pages/Academico/_ViewStart.cshtml` selecciona únicamente para estas páginas `Shared/_LayoutCatalogo.cshtml`; los recursos están bajo `/catalogo/` para evitar colisiones. La portada incorpora el parcial de accesos, y el menú del catálogo permite volver a Inicio. Las páginas públicas de la base no requieren sesión ni conexión a SQL.

La sesión usa el esquema compartido `Cookies` y la política `AdministrarCatalogoAcademico` (rol `Director`). Al integrar el módulo de seguridad debe registrarse el esquema de cookies una sola vez y conservarse la política del catálogo. No existe un usuario de acceso automático ni un modo anónimo para modificar datos. Esta rama implementa CU01/CU02; los demás módulos se incorporan desde sus entregas independientes.

## Pantallas

| Pantalla | Ruta | Operaciones |
| --- | --- | --- |
| P49 — Materias | `/Academico/Materias` | Buscar, filtrar por área y estado, consultar y desactivar con confirmación |
| P50 — Materia | `/Academico/Materias/Guardar` | Registrar materia |
| P50 — Modificación y detalle | `/Academico/Materias/Guardar/1` | Modificar; añadir `?detalle=true` para consulta |
| P51 — Cursos y paralelos | `/Academico/Cursos` | Filtrar por gestión, nivel, turno y disponibilidad; dar de baja con confirmación |
| P52 — Registro | `/Academico/Cursos/Guardar?tipo=curso` | Registrar curso y continuar con sus paralelos |
| P52 — Paralelo | `/Academico/Cursos/Guardar?tipo=paralelo` | Crear paralelo y consultar horario y paralelos existentes |

La interfaz conserva la distribución, tipografía, paleta y componentes de las pantallas institucionales. Los filtros y formularios funcionan con procesamiento en el servidor; JavaScript incorpora confirmaciones, menú móvil y vista previa del paralelo. No hay datos de demostración en las vistas. Los cupos incluyen inscripciones pendientes y activas de la gestión seleccionada; la regla de baja revisa todas las gestiones. Se muestra como próximo a completar desde el 80 % de ocupación, sin modificar la capacidad ni las reglas de inscripción.

Los registros nuevos nacen activos; la modificación de materias conserva su estado. Se implementan las operaciones de CU01/CU02: registro y modificación de materias, baja lógica de materias, registro de cursos y paralelos y baja de paralelos. El área es opcional, la letra es única por curso y turno y admite un carácter, y los límites de longitud coinciden con SQL Server.

Los estilos compilados se incluyen en el repositorio: Visual Studio no necesita Node para ejecutar. Para modificar estilos, con Node y npm instalados:

```powershell
npm ci
npm run build:css
```

Los archivos fuente están en `Styles/catalogo.css` y `tailwind.config.cjs`. Las fuentes Inter, JetBrains Mono y Material Symbols se incluyen localmente junto con sus licencias en `wwwroot/catalogo/fonts`. El script de estilos copia esos recursos desde sus paquetes; la interfaz no requiere servicios externos de fuentes o estilos.

## Esquema y reglas

- Las materias se relacionan con `AreaAcademica` mediante `idAreaAcademica`, opcional. Su código admite 15 caracteres, nombre 80 y descripción 250. La carga horaria semanal debe ser positiva.
- Los cursos tienen `nivel`, `grado`, `nombre` y `activo`. Se admiten Inicial, Primaria y Secundaria, con grados 1 a 6, conforme a las restricciones del esquema. La combinación nivel/grado es única.
- El ciclo del grupo se obtiene del `Turno` asociado al paralelo, no de una columna en Curso. Los turnos del esquema son `Manana`, `Tarde` y `Noche`.
- Un paralelo vincula curso y turno, tiene una letra A–Z y cupo positivo. La combinación curso/turno/letra es única; un curso inactivo no admite nuevos paralelos.
- Códigos y letras se normalizan a mayúsculas y los textos se recortan antes de validar longitudes.
- Eliminar una materia significa establecer `activo=0`. Se conservan las referencias de mallas, notas y recursos. Las consultas incluyen activos e inactivos y exponen `activo` para que el consumidor pueda filtrarlos.
- La baja de un paralelo se rechaza si tiene inscripciones Pendientes o Activas en cualquier gestión. La comprobación y actualización son una transacción serializable con bloqueo de las filas y rangos consultados.
- Los identificadores de negocio siguen reservados después de una baja. No se eliminan registros para permitir reutilizar códigos o combinaciones.
- Las bajas repetidas son idempotentes. Una referencia inexistente devuelve un error; nunca se crea un catálogo implícitamente.

Estas políticas conservan el historial compartido. Los módulos de inscripciones deberán comprobar que curso y paralelo estén activos al inscribir o trasladar un estudiante; esa operación pertenece a CU05/CU06.

## Sesión y permisos

El catálogo requiere una sesión autenticada mediante el esquema `Cookies` de ASP.NET Core y un claim de rol `Director`, correspondiente al catálogo de roles institucional. No se implementa el inicio de sesión ni se aceptan contraseñas simuladas de la base de prueba. El módulo de seguridad debe emitir la sesión mediante `SignInAsync` después de validar al usuario y su rol.

No existen accesos anónimos de administración, usuarios precargados en código ni encabezados de autenticación de desarrollo. El esquema de autenticación de pruebas está únicamente en el proyecto de tests y nunca se registra en la aplicación.

Para escrituras HTTP:

1. Con la sesión iniciada, solicitar `GET /api/academico/antiforgery` conservando las cookies.
2. Leer el campo `token` de la respuesta.
3. Enviar ese valor en `X-CSRF-TOKEN`, junto con las cookies de sesión y antifalsificación, en POST, PUT y DELETE. El token se vincula con el usuario de la sesión.

## Endpoints

Prefijo: `/api/academico`. Las respuestas de datos son JSON.

| Método | Ruta | Resultado |
| --- | --- | --- |
| GET | `/materias` | Todas las materias y su estado |
| GET | `/materias/{id}` | Materia seleccionada |
| POST | `/materias` | Registrar materia; 201 y cabecera Location |
| PUT | `/materias/{id}` | Modificar datos; conserva el estado |
| DELETE | `/materias/{id}` | Baja lógica; 204 |
| GET | `/cursos` | Cursos registrados |
| POST | `/cursos` | Registrar curso; 200 |
| GET | `/paralelos?idCurso=1` | Paralelos por curso; filtro opcional |
| POST | `/paralelos` | Registrar paralelo; 200 |
| DELETE | `/paralelos/{id}` | Dar de baja un paralelo; 204 |
| GET | `/areas-academicas` | Catálogo existente de áreas |
| GET | `/turnos` | Catálogo existente de turnos y horarios |
| GET | `/antiforgery` | Token para las escrituras autenticadas |

Ejemplos de cuerpos JSON:

```json
{"codigo":"MAT-201","nombre":"Matemática II","idAreaAcademica":1,"descripcion":"Álgebra","cargaHorariaSemanal":6}
```

```json
{"nivel":"Primaria","grado":1,"nombre":"Primero de Primaria"}
```

```json
{"idCurso":1,"idTurno":2,"letra":"C","cupoMaximo":30}
```

Se utiliza 400 para datos o token inválidos, 401 para falta de sesión, 403 para falta de permisos, 404 para registros inexistentes, 409 para duplicados o conflictos y 503 para indisponibilidad de SQL Server. Los errores funcionales usan Problem Details. No se devuelve SQL ni datos de conexión al cliente.

## Pruebas

```powershell
dotnet test SistemaDeGestionEscolar.slnx --configuration Release
```

Sin configuración adicional se ejecutan las pruebas de validación y seguridad; las pruebas de SQL aparecen explícitamente omitidas. Para ejecutar toda la suite con el script institucional:

```powershell
$env:PANITAS_SQL_SCRIPT = 'C:/bases/GestionEscolar_3Grupos_SQLServer.sql'
$env:PANITAS_TEST_SQL_SERVER = '(localdb)\MSSQLLocalDB'
dotnet test SistemaDeGestionEscolar.slnx --configuration Release
```

Se puede seleccionar otra instancia Windows mediante `PANITAS_TEST_SQL_SERVER`. La cuenta necesita permisos para crear y eliminar bases de prueba.

La suite reemplaza el nombre de la base del script por `PanitasTests_` seguido de un identificador aleatorio, crea una base exclusiva, ejecuta el esquema y sus datos, prueba la aplicación y elimina únicamente esa base al finalizar. No utiliza ni sobrescribe `GestionEscolar3Grupos`. El script institucional debe obtenerse del responsable de la BD; no forma parte de este módulo.

Para ejecutar también los flujos en Chromium:

```powershell
dotnet build SistemaDeGestionEscolar.slnx --configuration Release
powershell -ExecutionPolicy Bypass -File tests/SistemaDeGestionEscolar.CatalogoAcademico.Tests/bin/Release/net10.0/playwright.ps1 install chromium
$env:PANITAS_BROWSER_TESTS = '1'
dotnet test SistemaDeGestionEscolar.slnx --configuration Release
```

Si Microsoft Edge ya está instalado, puede omitirse la instalación de Chromium y establecer `PANITAS_BROWSER_CHANNEL=msedge`. Las pruebas de navegador usan HTTPS, una base temporal y autenticación exclusiva del ensamblado de pruebas. Cubren registro, consulta, edición, duplicados, confirmaciones, bajas, cambio de gestión y navegación móvil. Generan capturas en `artifacts/pantallas` bajo el directorio de ejecución de pruebas. No agregan mecanismos de acceso a la aplicación publicada.

Se verifica registro, consulta, edición y bajas, restricciones y duplicados, conservación de referencias, catálogos, inscripciones que impiden una baja y creación concurrente del mismo código. La autenticación de pruebas se inyecta en el host de pruebas y permite verificar también respuestas 401/403 y protección antifalsificación.

La suite contiene 48 pruebas al incorporar las comprobaciones de compatibilidad con la base: portada y privacidad accesibles, recursos propios servidos correctamente, estado de salud independiente de SQL y navegación desde el layout compartido al layout del catálogo. El host de pruebas activa `UseStaticWebAssets()` para resolver también las URL con huella que genera `MapStaticAssets`; el recorrido de navegador comprueba que scripts, estilos y fuentes no devuelvan errores HTTP.
