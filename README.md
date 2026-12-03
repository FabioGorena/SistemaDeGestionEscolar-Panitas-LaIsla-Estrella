# Gestión escolar — catálogo académico

Backend de gestión de materias, cursos y paralelos (CU01 y CU02). Aplicación ASP.NET Core Razor Pages en C# y .NET 10, con endpoints JSON y persistencia sobre SQL Server. Las pantallas se incorporan en una etapa posterior.

## Abrir y ejecutar

1. Instalar el SDK .NET 10 y SQL Server o SQL Server Express LocalDB. Usar una versión de Visual Studio compatible con .NET 10 y la carga de trabajo ASP.NET y desarrollo web.
2. Abrir `EscuelaPanitas.sln`. Seleccionar `EscuelaPanitas.Web` como proyecto de inicio.
3. Disponer de la base institucional `GestionEscolar3Grupos`. La aplicación consume su esquema existente; no ejecuta migraciones, ni crea o elimina bases al arrancar.
4. En desarrollo, la conexión predeterminada utiliza LocalDB con autenticación integrada de Windows. Para otra instancia, configurar `ConnectionStrings:GestionEscolar` mediante secretos de usuario o la variable `ConnectionStrings__GestionEscolar`.
5. Ejecutar el perfil `EscuelaPanitas.Web`. El servicio de proceso está en `https://localhost:7185/health`; no comprueba la disponibilidad de SQL Server. La raíz no tiene una pantalla de inicio.

```powershell
dotnet restore EscuelaPanitas.sln
dotnet build EscuelaPanitas.sln --configuration Release
dotnet run --project src/EscuelaPanitas.Web
```

El certificado HTTPS local se puede preparar con `dotnet dev-certs https --trust`. Las cookies de sesión y antifalsificación requieren HTTPS.

## Proyectos

| Proyecto | Responsabilidad |
| --- | --- |
| `EscuelaPanitas.Academico` | Contratos, normalización y validaciones de los casos de uso |
| `EscuelaPanitas.Infrastructure` | Consultas SQL parametrizadas y escrituras transaccionales |
| `EscuelaPanitas.Web` | Host Razor Pages, endpoints, permisos y respuestas HTTP |
| `EscuelaPanitas.Academico.Tests` | Validación, seguridad HTTP e integración con SQL Server |

Los servicios se registran con inyección de dependencias. Los futuros PageModel pueden utilizar `CatalogoAcademicoService` directamente; las peticiones de las páginas mantienen la protección antifalsificación de Razor Pages.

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
dotnet test EscuelaPanitas.sln --configuration Release
```

Sin configuración adicional se ejecutan las pruebas de validación y seguridad; las pruebas de SQL aparecen explícitamente omitidas. Para ejecutar toda la suite con el script institucional:

```powershell
$env:PANITAS_SQL_SCRIPT = 'C:/bases/GestionEscolar_3Grupos_SQLServer.sql'
$env:PANITAS_TEST_SQL_SERVER = '(localdb)\MSSQLLocalDB'
dotnet test EscuelaPanitas.sln --configuration Release
```

Se puede seleccionar otra instancia Windows mediante `PANITAS_TEST_SQL_SERVER`. La cuenta necesita permisos para crear y eliminar bases de prueba.

La suite reemplaza el nombre de la base del script por `PanitasTests_` seguido de un identificador aleatorio, crea una base exclusiva, ejecuta el esquema y sus datos, prueba la API y elimina únicamente esa base al finalizar. No utiliza ni sobrescribe `GestionEscolar3Grupos`. El script institucional debe obtenerse del responsable de la BD; no forma parte de este módulo.

Se verifica registro, consulta, edición y bajas, restricciones y duplicados, conservación de referencias, catálogos, inscripciones que impiden una baja y creación concurrente del mismo código. La autenticación de pruebas se inyecta en el host de pruebas y permite verificar también respuestas 401/403 y protección antifalsificación.
