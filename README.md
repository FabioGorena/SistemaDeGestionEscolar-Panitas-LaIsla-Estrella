# Grupo Estrella · Sistema de Gestión Escolar

Base de gestión de libros y recursos didácticos de la Unidad Educativa Simón Bolívar. Incluye inicio y cierre de sesión con SQL Server, inventario, catálogo y navegación de P01 a P16. Los CU04, CU05 y CU07 incorporan historial de préstamos, estadísticas de uso y alertas. Las operaciones pendientes de otros CU se indican en la matriz de pantallas.

## Abrir y ejecutar

1. Abre [GrupoEstrella.sln](GrupoEstrella.sln) en Visual Studio 2026 con la carga **ASP.NET y desarrollo web**. Selecciona `Estrella.Web` como proyecto de inicio.
2. Configura la conexión a una instancia que ya tenga `GestionEscolar3Grupos`. Desde Visual Studio puedes abrir **Administrar secretos de usuario** en el proyecto web. Desde PowerShell, ejecuta lo siguiente en la raíz.

   ```powershell
   dotnet --info
   dotnet restore GrupoEstrella.sln
   dotnet build GrupoEstrella.sln --no-restore
   dotnet user-secrets set 'ConnectionStrings:GestionEscolar' 'Server=<INSTANCIA_SQL>;Database=GestionEscolar3Grupos;Integrated Security=True;Encrypt=True' --project src/Estrella.Web
   dotnet run --project src/Estrella.Web --launch-profile Estrella.Web
   ```

3. Abre [el perfil HTTPS](https://localhost:7148/Cuenta/IniciarSesion). El perfil `Estrella.Web` carga `Development` y redirige desde `http://localhost:5148`. Si falta el certificado de desarrollo, en tu equipo puedes ejecutarlo con `dotnet dev-certs https --trust`.

La base se probó con .NET SDK **10.0.401**, Visual Studio Community 2026 **18.10.3**, EF Core SQL Server y Design **10.0.13**, `dotnet-ef` **10.0.14** y SQL Server LocalDB **17.0.4025.3**. La compatibilidad del IDE depende de la banda del SDK. [Compatibilidad de .NET y Visual Studio](https://learn.microsoft.com/dotnet/core/porting/versioning-sdk-msbuild-vs).

La alternativa para el host es la variable de entorno `ConnectionStrings__GestionEscolar`. Para autenticación SQL suministra `User ID` y `Password` desde la configuración privada del entorno. Usa un certificado de servidor de confianza con `Encrypt=True`. Para una instancia LocalDB de desarrollo con certificado local, el ejemplo integrado probado es el siguiente. [Configuración de secretos en desarrollo](https://learn.microsoft.com/aspnet/core/security/app-secrets?view=aspnetcore-10.0).

```powershell
dotnet user-secrets set 'ConnectionStrings:GestionEscolar' 'Server=(localdb)\MSSQLLocalDB;Database=GestionEscolar3Grupos;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5' --project src/Estrella.Web
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -d GestionEscolar3Grupos -Q "SELECT DB_NAME() AS Base, COUNT(*) AS Recursos FROM dbo.vw_RecursoDisponibilidad;"
```

**El SQL adjunto recrea la base.** Configura modo de usuario único con rollback inmediato, ejecuta `DROP DATABASE` y luego crea tablas y datos. El arranque de Estrella usa el esquema existente sin DDL ni carga automática. Para regenerar el modelo usa los metadatos de una instancia ya instalada.

## Modelo DB-first

- `Estrella.Application` define los contratos de lectura, los DTO, la validación de filtros y las reglas de acceso. Depende de .NET.
- `Estrella.Infrastructure` consulta SQL Server mediante `GestionEscolarContext`. `Datos/Entidades` y `Datos/GestionEscolarContext.cs` son la salida de ingeniería inversa. `GestionEscolarContext.Esquema.cs` fija `dbo`. Los adaptadores y las proyecciones tienen sus propios archivos.
- `Estrella.Web` registra la infraestructura, Razor Pages y los controladores con `ApiController`. P03, P05 y las consultas JSON comparten `ConsultaRecursos`.

En la base inicial se contrastaron 21 tablas en LocalDB (columnas, nulabilidad, longitudes, valores predeterminados, claves, índices únicos y restricciones) y las dos definiciones de vistas con el DDL adjunto. Coincidieron los elementos del modelo seleccionado. Las tablas y vistas de Estrella materializan las especializaciones de `Recurso` mediante FK y PK compartidas, con libros y materiales en tablas propias. Se incluye `AreaAcademica` para conservar la relación de `Materia` y `GestionAcademica` para la cabecera. CU05 incorpora `Inscripcion`, `Paralelo` y `Curso` por ingeniería inversa para buscar el curso correspondiente a la fecha del préstamo. `Docente`, `Periodo` y `Turno` quedan para los flujos que necesiten consultar esas tablas. La vista de disponibilidad cuenta como total todos los ejemplares salvo `Baja` y como disponibles los que están en `Disponible`. Los estados `Perdido` y `Danado` siguen contando en el total. La interfaz traduce las etiquetas y conserva los valores SQL en los DTO.

`vw_HistorialPrestamos` y `vw_RecursoDisponibilidad` se mapean como vistas sin clave. `HistorialPrestamosSql.PorRecurso()` proyecta una fila por préstamo y recurso. `cantidad` cuenta detalles de préstamo, `cantidadProcesada` cuenta detalles de devolución vinculados al mismo préstamo, y `cantidadRecibida` descuenta los detalles con resultado `Perdido`. CU04 reutiliza esta proyección y CU05 agrega directamente sobre la vista de historial. Las restricciones CHECK se verifican en el servidor SQL.

### Regenerar el modelo en otra copia de trabajo

Ejecuta el siguiente bloque en una copia separada de la rama que contiene el modelo ampliado, con la misma configuración local. `--force` actualiza los archivos generados de esa copia. Revisa el diff de `Datos/GestionEscolarContext.cs` y `Datos/Entidades` antes de trasladar los cambios. [Ingeniería inversa en EF Core](https://learn.microsoft.com/ef/core/managing-schemas/scaffolding/).

```powershell
# Instalar solo cuando falte esta versión de la herramienta
dotnet tool install --global dotnet-ef --version 10.0.14

$env:ASPNETCORE_ENVIRONMENT = 'Development'
$objetos = @(
  'Recurso','Libro','MaterialDidactico','Ejemplar','Solicitud','Prestamo',
  'DetallePrestamo','Devolucion','DetalleDevolucion','Multa','Restriccion',
  'Persona','Usuario','Rol','Estudiante','Personal','Materia','AreaAcademica',
  'Notificacion','Auditoria','GestionAcademica','Inscripcion','Paralelo','Curso',
  'vw_RecursoDisponibilidad','vw_HistorialPrestamos'
)
$tablas = foreach ($objeto in $objetos) { '--table'; "dbo.$objeto" }
dotnet ef dbcontext scaffold 'Name=ConnectionStrings:GestionEscolar' Microsoft.EntityFrameworkCore.SqlServer `
  --project src/Estrella.Infrastructure --startup-project src/Estrella.Web `
  --context GestionEscolarContext --context-dir Datos --output-dir Datos/Entidades `
  --context-namespace Estrella.Infrastructure.Datos --namespace Estrella.Infrastructure.Datos.Entidades `
  --no-onconfiguring --no-pluralize --force @tablas
```

## Acceso y cuentas de prueba

P01 acepta usuario o correo. Busca en `Usuario` y `Persona` antes de validar la contraseña. Si hay más de una coincidencia, el acceso se rechaza con el mismo mensaje de credenciales inválidas. Se exige usuario, persona y perfil activos, con rol de la base. Director se vincula a `Personal` Directivo y Bibliotecario a `Personal` Apoyo. El inicio de sesión usa `IPasswordHasher` y revalida la cuenta en cada solicitud con cookie. Cerrar sesión exige un POST con antiforgery. El destino predeterminado de Estudiante es el catálogo y el de Director y Bibliotecario es el dashboard. La cookie habitual vence tras ocho horas de inactividad y se elimina al cerrar el navegador. Si se marca **Mantener sesión activa**, la cookie inicial persiste siete días.

| Usuario de prueba | Rol | Perfil | Destino |
| --- | --- | --- | --- |
| `estrella.prueba.estudiante` | Estudiante | `Estudiante` con código RUDE dedicado | `/Estrella/Catalogo` |
| `estrella.prueba.director` | Director | `Personal` Directivo | `/` |
| `estrella.prueba.bibliotecario` | Bibliotecario | `Personal` Apoyo | `/` |

En una instancia del equipo que aún no tenga las cuentas, ejecuta el alta en una terminal interactiva. Sustituye el nombre de servidor por el mismo valor que configuraste en la conexión.

```powershell
dotnet run --project src/Estrella.Web --launch-profile Estrella.Web -- --aprovisionar-cuentas --servidor '(localdb)\MSSQLLocalDB'
```

El comando consulta el destino antes de pedir contraseñas. Cada cuenta faltante requiere una clave temporal distinta de 16 a 256 caracteres por entrada oculta, en el orden Estudiante, Director y Bibliotecario. Para una integración con tu gestor local usa `--entrada-redirigida` y entrega una línea de entrada por cuenta faltante, en ese mismo orden. El alta enlaza perfiles y personas en una transacción. Si ya existen las tres cuentas completas, termina sin pedir claves. Una colisión, un perfil incompleto o la ausencia de un rol detiene el alta. Pasa las claves al equipo por un gestor de secretos compartido o un canal privado.

En la máquina donde se hizo el alta inicial, las contraseñas se guardaron en `%LOCALAPPDATA%\GrupoEstrella\cuentas-prueba.clixml` cifradas mediante DPAPI para el usuario de Windows que aprovisionó las cuentas. Para copiar una clave desde tu propia sesión de Windows a un gestor privado, ejecuta lo siguiente, sustituyendo el nombre del usuario cuando corresponda.

```powershell
$cuentas = Import-Clixml -LiteralPath (Join-Path $env:LOCALAPPDATA 'GrupoEstrella\cuentas-prueba.clixml')
$cuenta = $cuentas | Where-Object UserName -eq 'estrella.prueba.estudiante'
$cuenta.GetNetworkCredential().Password | Set-Clipboard
```

Para probar P01, abre una ventana privada por rol, inicia sesión, verifica el destino y usa el menú de perfil para cerrar sesión. Para desactivar las cuentas después de las pruebas, el administrador debe verificar los tres usuarios de la tabla con las CI ficticias `ESTRELLA-QA-01` a `ESTRELLA-QA-03`, sus roles y sus perfiles. Puede cambiar únicamente esos `Usuario.estado` a `Inactivo`. La próxima solicitud que use esas sesiones perderá el acceso. [Cookies de ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0).

## Pantallas y responsables

**E** = Estudiante, **D** = Director, **B** = Bibliotecario. Docente se integra en una fase posterior.

| Pantalla | Responsable | Ruta | Acceso y estado |
| --- | --- | --- | --- |
| P01 · Sistema de Gestión Escolar — SGE | Base común | `/Cuenta/IniciarSesion` | Pública · Login SQL |
| P02 · Dashboard administrativo | Base común | `/` | D/B · Accesos de Estrella y gestión vigente. Inscripciones y paneles por integrar |
| P03 · Gestión de recursos (CU01) | Fabio Mateo Gorena Orellana | `/Estrella/Recursos` | D/B · Inventario y disponibilidad SQL. B · Enlace a modificar |
| P04 · Registrar y modificar recurso (CU01) | Fabio Mateo Gorena Orellana | `/Estrella/Recursos/Formulario/{id?}` | D/B · Ficha y ejemplares en SQL. B · Alta, modificación, cambio de estado y baja lógica, alta y estado de ejemplares, con auditoría |
| P05 · Catálogo de recursos disponibles | Susan Dilana Romero Valdez | `/Estrella/Catalogo` | E · Catálogo SQL. La pestaña Mis solicitudes queda pendiente |
| P06 · Solicitar recurso (CU02) | Susan Dilana Romero Valdez | `/Estrella/Solicitudes/Nueva/{idRecurso}` | E · Ficha SQL. Envío pendiente |
| P07 · Gestión de solicitudes (CU02) | Susan Dilana Romero Valdez | `/Estrella/Solicitudes` | B · Bandejas y operaciones pendientes. Enlace a P08 |
| P08 · Gestión de préstamos | Susan Dilana Romero Valdez | `/Estrella/Prestamos` | B · Consultas pendientes. Enlace a P09 |
| P09 · Gestionar devolución (CU03) | Constanza Mariana Olgin Flores | `/Estrella/Devoluciones/{idPrestamo?}` | B · Consulta operativa y registro pendientes |
| P10 · Historial personal de préstamos (CU04) | Matias Andres Villafuerte Ruiz | `/Estrella/Historial/Personal` | E · Indicadores, filtros, paginación y detalle propios en SQL |
| P11 · Historial general de préstamos (CU04) | Matias Andres Villafuerte Ruiz | `/Estrella/Historial/General` | D/B · Búsqueda, filtros, paginación y detalle en SQL. Recibe recurso y fechas desde P13 |
| P12 · Estadísticas de utilización de recursos (CU05) | Matias Andres Villafuerte Ruiz | `/Estrella/Uso` | D/B · Indicadores, clasificaciones, distribuciones y existencias bajas en SQL |
| P13 · Historial de uso de un recurso (CU05) | Matias Andres Villafuerte Ruiz | `/Estrella/Uso/Detalle/{idRecurso}` | D/B · Ficha, evolución mensual, usuarios recientes y enlace filtrado a P11 |
| P14 · Gestión de multas y restricciones (CU06) | Constanza Mariana Olgin Flores | `/Estrella/Multas` | D/B · Lectura pendiente. Las futuras operaciones corresponden a B |
| P15 · Centro de notificaciones (CU07) | Matias Andres Villafuerte Ruiz | `/Estrella/Notificaciones` | E · Avisos entregados, filtros, contador y marcado. Enlace a P10 por préstamo propio |
| P16 · Control administrativo de alertas (CU07) | Matias Andres Villafuerte Ruiz | `/Estrella/Alertas` | D/B · Indicadores y consulta en SQL. B · Generación y reenvío por Sistema |

Usa `Pages/Shared/_Layout.cshtml`, `_Sidebar`, `_Topbar` y `_LayoutCuenta` para las nuevas vistas. `_Cabecera`, `_FichaRecurso`, `_FiltroRecursos`, `_Paginacion`, `_Estado`, `_EstadoVisual` y el Tag Helper `sge-icon` reúnen los patrones de Stitch. Las clases de `wwwroot/css/sge.css` cubren botones, campos, pestañas, tablas, tarjetas y paneles. La barra lateral pasa a un diálogo móvil con control por teclado. El partial `_Confirmacion` se usa en el cierre de sesión y recibe las etiquetas del formulario por atributos `data-confirmar` y `data-confirmar-detalle`. El perfil ofrece cierre de sesión y la cabecera muestra la gestión en curso si su intervalo está vigente. El contador de la cabecera de Estudiante consulta los mismos avisos sin leer que P15. Las fuentes Inter, JetBrains Mono y Material Symbols se sirven desde el repositorio con sus licencias. [Material Symbols](https://developers.google.com/fonts/docs/material_symbols).

## Contratos HTTP

Todas las rutas tienen prefijo `/api/estrella`. Los GET implementados usan orden por nombre e identificador, `pagina` desde 1 y `tamanoPagina` entre 1 y 50 (12 por defecto). Los filtros soportados son `q`, `tipo`, `disponibilidad` (`ConStock` o `SinStock`) y, para el inventario, `estado`. `q` busca por código, nombre, autor o ubicación. El catálogo se restringe a Estudiante y excluye `Baja`. Las fichas muestran el stock de la vista y pueden indicar que se agotó.

```json
{
  "items": [{"idRecurso": 1, "codigo": "LIB-001", "nombre": "Álgebra de Baldor",
    "tipo": "Libro", "estado": "Disponible", "ubicacion": "Estante A-1",
    "autor": "Aurelio Baldor", "materia": null, "descripcion": "Texto de consulta de álgebra",
    "cantidadTotal": 3, "cantidadDisponible": 2}],
  "pagina": 1, "tamanoPagina": 12, "total": 1
}
```

En listados futuros aplica `q`, `tipo`, `estado`, `rol`, `idRecurso`, `desde`, `hasta`, `pagina` y `tamanoPagina` donde estén indicados. Usa días del calendario escolar para `desde` y `hasta` y traduce el fin inclusivo a un límite exclusivo en SQL. Muestra fechas en `dd/MM/yyyy` y horas en `HH:mm`. Un `400` indica una entrada inválida, `401` sesión ausente, `403` rol insuficiente, `404` dato ausente o ajeno, `409` conflicto de estado y `503` SQL no disponible. Usa `ProblemDetails` y `ValidationProblemDetails`. En futuras escrituras JSON los controladores validan antiforgery mediante `X-CSRF-TOKEN` con el token de solicitud y la cookie correspondiente. Los responsables y estados de las transiciones se resuelven en el servidor. [Antiforgery en ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0).

### CU01 · Gestionar recursos · Fabio Mateo Gorena Orellana

`ControlRecurso` en el UML. La ficha devuelve `recurso` (DTO de listado), `fechaRegistro`, `isbn`, `editorial`, `anioPublicacion`, `idMateria`, `formato`, `nivel` y coherencia de las fichas de subtipo. Disponibilidad devuelve `idRecurso`, `estado`, `cantidadTotal` y `cantidadDisponible`.

| Método y ruta | Rol | Estado y éxito |
| --- | --- | --- |
| `GET /recursos` | D/B | Disponible · 200, filtros y página |
| `GET /recursos/{id}` | D/B | Disponible · 200, ficha |
| `GET /recursos/{id}/disponibilidad` | D/B | Disponible · 200, disponibilidad actual |
| `POST /recursos` | B | Disponible · 201, ficha creada |
| `PUT /recursos/{id}` | B | Disponible · 200, ficha modificada |
| `PATCH /recursos/{id}/estado` | B | Disponible · 204 |
| `GET /recursos/{id}/ejemplares` | D/B | Disponible · 200, listado paginado por estado |
| `POST /recursos/{id}/ejemplares` | B | Disponible · 201, ejemplares creados |
| `PATCH /recursos/{id}/ejemplares/{idEjemplar}/estado` | B | Disponible · 204 |

DTO de alta o modificación, por ejemplo `{"codigo":"LIB-009","nombre":"Atlas","tipo":"Libro","ubicacion":"A-2","libro":{"autor":"Autor","isbn":null}}`. Para material se envía `materialDidactico` con `idMateria`, `formato` y `nivel`. Comprueba que el subtipo coincida con `tipo` y que exista la materia cuando se indique. El título del libro se guarda en `Recurso.nombre`. Stitch propone una categoría de material y «Primaria y Secundaria». El SQL ofrece formato y los niveles individuales `Inicial`, `Primaria` y `Secundaria`. Para estados usa `{"estado":"Baja"}` y para un ejemplar nuevo `{"codigoInventario":"LIB-009-01"}`. Verifica longitudes, unicidad, pertenencia y compatibilidad con el préstamo en curso. Ajusta existencias mediante ejemplares individuales con historial conservado. Detalle de reglas, validaciones y pruebas en [docs/CU01-Gestionar-recursos.md](docs/CU01-Gestionar-recursos.md).

Implementación: `ControlRecurso` (Application) valida y orquesta, `EscrituraRecursosSql` (Infrastructure) escribe en una transacción serializable con `sp_getapplock` (`Estrella.CU01`) y registra cada alta, modificación y cambio de estado en `Auditoria`. El alta recibe `cantidad` (0 a 200) y crea ejemplares `CODIGO-01`, `CODIGO-02`…; para agregar más se envía `{"cantidad":3}` a `POST /recursos/{id}/ejemplares`. El tipo no cambia después del registro. Los estados manuales del recurso son `Disponible`, `EnReparacion`, `Danado` y `Baja` (con `motivo` obligatorio), y los del ejemplar `Disponible`, `EnReparacion`, `Danado`, `Perdido` y `Baja`. `Prestado` lo asignan los préstamos. Las respuestas siguen la convención: `400` datos inválidos, `403` rol, `404` recurso o ejemplar ajeno, `409` baja con préstamos o solicitudes abiertas, ejemplar en préstamo o inventario ocupado.

### CU02 · Gestionar solicitudes · Susan Dilana Romero Valdez

`ControlSolicitud` en el UML. La disponibilidad por fechas es un contrato posterior. P06 muestra la ficha con stock actual y las modalidades SQL `Sala`, `Aula` y `Domicilio`. Una reserva de espacio necesita su propio modelo de intervalo y espacio.

| Método y ruta | Rol | Estado y éxito |
| --- | --- | --- |
| `GET /catalogo` | E | Disponible · 200, filtros y página |
| `GET /catalogo/{idRecurso}` | E | Planificado · 200, ficha visible |
| `GET /catalogo/{idRecurso}/disponibilidad` | E | Planificado · 200, disponibilidad para cantidad y fechas |
| `GET /solicitudes/mias` | E | Planificado · 200, listado propio por estado y período |
| `POST /solicitudes` | E | Planificado · 201, solicitud creada |
| `GET /solicitudes` | B | Planificado · 200, por búsqueda, tipo, estado y fechas |
| `GET /solicitudes/{id}` | B | Planificado · 200, detalle |
| `POST /solicitudes/{id}/aprobar` | B | Planificado · 200, solicitud aprobada |
| `POST /solicitudes/{id}/rechazar` | B | Planificado · 200, solicitud rechazada |
| `POST /solicitudes/{id}/entregar` | B | Planificado · 200, préstamo enlazado |
| `GET /prestamos` | B | Planificado · 200, listado operativo por estado, recurso y fechas |
| `GET /prestamos/{id}` | B | Planificado · 200, cabecera y ejemplares |

Solicitud `{"idRecurso":1,"cantidadSolicitada":1,"tipoPrestamo":"Sala","fechaInicioUso":"2026-12-07T09:00:00","fechaFinSolicitada":"2026-12-07T11:00:00"}`. Usa cantidad positiva, fin posterior al inicio y recurso elegible. Comprueba solapamientos, restricciones y stock al solicitar y al entregar, y consulta la identidad desde la sesión. Aprobar recibe `{"cantidadAprobada":1}` entre uno y lo solicitado. Rechazar recibe `{"motivoRechazo":"No hay existencias para el intervalo"}` de hasta 300 caracteres. Entregar recibe `{"idsEjemplar":[2],"fechaDevolucionPrevista":"2026-12-07T11:00:00"}`. La aprobación y la entrega son transiciones distintas. Haz la entrega en una transacción que compruebe y reserve cada ejemplar concurrentemente, cree el préstamo y detalles y cambie los estados. `UX_Prestamo_Solicitud` garantiza un préstamo por solicitud. En reintentos recupera el préstamo existente si coincide con la entrega previa. Reporta conflicto si los datos difieren.

### CU03 · Gestionar devoluciones · Constanza Mariana Olgin Flores

`ControlDevolucion` en el UML.

| Método y ruta | Rol | Estado y éxito |
| --- | --- | --- |
| `GET /devoluciones/prestamos/{idPrestamo}` | B | Planificado · 200, préstamo y detalles elegibles |
| `POST /devoluciones` | B | Planificado · 201, devolución y estado resultante |

Ejemplo `{"idPrestamo":2,"fechaDevolucion":"2026-12-07T11:30:00","observaciones":"Entrega parcial","detalles":[{"idDetallePrestamo":3,"resultado":"Bueno"}]}`. Resultados `Bueno`, `Danado` y `Perdido`. Verifica que el detalle pertenece a ese préstamo y que se procese una sola vez mediante la unicidad de `DetalleDevolucion.idDetallePrestamo`. Compara la fecha real con la prevista para detectar atraso, incluso si también hay daño o pérdida. Registra cabecera, detalles e incidencias y actualiza ejemplares y cabecera de préstamo en una transacción. Un préstamo abierto con entregas parciales pasa a `DevueltoParcial`. Al procesar todos los detalles pasa a `Devuelto` con fecha de cierre. Comparte la referencia de incidencia con CU06.

### CU04 · Consultar historial de préstamos · Matias Andres Villafuerte Ruiz

`ControlPrestamo` en el UML. P10 y P11 usan `ConsultaHistorial` y el mismo servicio que la API. Los listados devuelven `items`, `pagina`, `tamanoPagina`, `total` e `indicadores`.

| Método y ruta | Rol | Respuesta |
| --- | --- | --- |
| `GET /historial/prestamos/mio` | E | Disponible · 200, historial propio |
| `GET /historial/prestamos` | D/B | Disponible · 200, historial administrativo |
| `GET /historial/prestamos/{id}` | D/B y E propietario | Disponible · 200, detalle con relaciones verificadas |

Los listados aceptan `desde`, `hasta`, `estado`, `pagina` y `tamanoPagina`. El historial general acepta también `q` (ID, código calculado `PRE-000001`, prestatario, nombre o código de recurso), `rol` (nombre actual en `Rol` o `Sin dato`) e `idRecurso`. Las fechas filtran `fechaPrestamo`. El fin incluye el día seleccionado. El orden es fecha e ID de préstamo descendentes e ID del recurso ascendente. P10 aplica el `idPersona` autenticado a todas sus consultas. El detalle de un préstamo inexistente o ajeno devuelve `404` para Estudiante.

El listado usa `vw_HistorialPrestamos` mediante `HistorialPrestamosSql.PorRecurso()`. Una operación con varios recursos aporta una fila por recurso. Un préstamo sin recursos se muestra con «Sin dato». Los indicadores cuentan préstamos distintos en los filtros actuales de persona, búsqueda, rol, recurso y fechas antes de aplicar el estado.

- `Activo` abarca préstamos con unidades pendientes y dentro del plazo. Incluye devoluciones parciales vigentes. `DevueltoParcial` filtra préstamos con unidades procesadas y pendientes, aunque ya hayan vencido.
- `Devuelto` requiere al menos un ejemplar y que todos hayan sido procesados. `Vencido` requiere que haya pasado la fecha prevista y queden unidades pendientes.
- `ConIncidencia` incluye atraso vigente, procesamiento posterior a la fecha prevista, daño (`Danado`) o pérdida (`Perdido`). Las devoluciones se comprueban contra la cabecera del mismo préstamo y sus detalles. Las restricciones requieren, además, la misma persona y un vínculo a un detalle de devolución verificable.

El detalle entrega la cabecera, recursos y ejemplares, fechas previstas y reales, devoluciones, observaciones y restricciones vinculadas. `cantidadProcesada` cuenta todos los detalles de devolución válidos y `cantidadRecibida` excluye `Perdido`. P10 acepta `?idPrestamo={id}#detalle-prestamo` desde los enlaces de P15.

### CU05 · Consultar historial de uso de recursos · Matias Andres Villafuerte Ruiz

`ControlUsoRecurso` en el UML. P12 y P13 usan `ConsultaUso` y las vistas `vw_HistorialPrestamos` y `vw_RecursoDisponibilidad`.

| Método y ruta | Rol | Respuesta |
| --- | --- | --- |
| `GET /uso/resumen` | D/B | Disponible · 200, indicadores, clasificaciones, distribuciones y existencias bajas |
| `GET /uso/recursos/{idRecurso}` | D/B | Disponible · 200, ficha, evolución mensual y usuarios recientes |

El período se aplica a `fechaPrestamo` desde las 00:00 del inicio hasta las 00:00 del día siguiente al fin. Sin fechas se usa el año en curso hasta hoy. Al indicar solo el fin se usa el 1 de enero del mismo año. Al indicar solo el inicio se usa el 31 de diciembre de ese año. Las fechas se interpretan como hora civil de `America/La_Paz`, acorde a los valores `datetime2(0)` del esquema.

- **Préstamos distintos** cuenta IDs de préstamo únicos. **Préstamos por recurso** cuenta pares préstamo/recurso. **Unidades prestadas** suma el número de ejemplares de los pares. Las distribuciones informan pares y unidades, con el tipo de recurso y el rol actual que vincula `Usuario` con `Rol` cuando existe.
- Las clasificaciones toman recursos vigentes del inventario y las ordenan por pares, luego nombre e ID. Se muestran hasta ocho por clasificación. La de mayor uso requiere al menos un préstamo y la de menor uso incluye cero. Los recursos `Baja` quedan fuera de las clasificaciones y de existencias bajas. Sus préstamos previos siguen contándose en el período histórico.
- El stock bajo usa `cantidadDisponible <= umbralStock`. La configuración `Estrella:Uso:UmbralStock` parte de 2 y puede sustituirse en P12 o en la consulta por cualquier entero no negativo. `pagina` y `tamanoPagina` controlan la tabla de stock bajo en P12 y los usos recientes en P13.
- P13 completa con cero los meses sin actividad. Muestra el curso cuando hay una única inscripción activa anterior o simultánea al préstamo en una gestión que abarca esa fecha. El curso y paralelo se obtienen de sus relaciones SQL. Un curso sin respaldo se muestra como «Sin dato». El esquema conserva el rol actual y el rol histórico se muestra como «Sin dato». El enlace a P11 conserva el ID de recurso y las fechas efectivas.

### CU06 · Gestión de Multas · Constanza Mariana Olgin Flores

`ControlMulta` en el UML. `Multa` es una regla de sanción y `Restriccion` representa su aplicación a una persona. La base modela restricciones de préstamo.

| Método y ruta | Rol | Estado y éxito |
| --- | --- | --- |
| `GET /multas` | B | Planificado · 200, reglas por causa y vigencia |
| `POST /multas` | B | Planificado · 201, regla creada |
| `PUT /multas/{id}` | B | Planificado · 200, regla actualizada |
| `GET /restricciones` | D/B | Planificado · 200, por búsqueda, estado y fechas |
| `POST /restricciones` | B | Planificado · 201, restricción aplicada |
| `GET /restricciones/{id}` | D/B | Planificado · 200, detalle |
| `POST /restricciones/{id}/finalizar` | B | Planificado · 200, restricción finalizada |

Regla `{"nombre":"Retraso en devolución","causa":"Retraso","tipoRestriccion":"SuspensionPrestamo","duracionDias":7,"vigenteDesde":"2026-12-01T00:00:00","activa":true}`. Aplicación `{"idPersona":9,"idMulta":1,"idDetalleDevolucion":null,"motivoAplicado":"Entrega fuera de plazo"}`. Causas SQL `Retraso`, `Dano` y `Perdida`. Aplica una regla vigente en la fecha de la incidencia y deriva la fecha final de `duracionDias` cuando exista. La semilla SQL usa 7 días para retraso y Stitch ilustra 14. La duración se lee de la regla persistida. Las transiciones usan `Vigente`, `Finalizada` y `Anulada`. «Pendiente» y «Resuelta» son etiquetas de Stitch. La cantidad permitida para `LimiteCantidad` necesita una fuente y una regla acordadas.

### CU07 · Control de alertas · Matias Andres Villafuerte Ruiz

`ControlAlerta` y `Notificacion` en el UML. P15, P16, el contador de Estudiante y la API comparten `ControlAlertas`.

| Método y ruta | Rol | Respuesta |
| --- | --- | --- |
| `GET /notificaciones/mias` | E | Disponible · 200, lista paginada y total de avisos sin leer |
| `PATCH /notificaciones/{id}/leida` | E destinatario | Disponible · 204, idempotente |
| `POST /notificaciones/mias/marcar-leidas` | E | Disponible · 200 con `{"cantidadMarcada":2}` |
| `GET /alertas` | D/B | Disponible · 200, lista paginada e indicadores de estado |
| `POST /alertas/{id}/reenviar` | B | Disponible para Sistema · 200 con estado, intentos y fecha de envío |

P15 acepta `noLeidas=true`. P16 acepta `estado`, `canal`, `tipo`, `desde` y `hasta` sobre la fecha de creación. Ambos aceptan paginación y ordenan de forma descendente por fecha e ID. P15 usa la fecha de entrega cuando existe. P16 muestra la última fecha de envío que guarda el esquema. El usuario de sesión y la referencia verificable delimitan los avisos visibles. P15 muestra los entregados (`Enviada`, `Leida`) y marca únicamente `Enviada`. Repetir el marcado individual devuelve `204`. Un ID fuera del ámbito devuelve `404`. El marcado masivo no necesita cuerpo JSON. Envía el token antiforgery de la página en `X-CSRF-TOKEN` junto con las cookies de sesión y antiforgery.

| `tipo` | `entidadReferencia` | Evento |
| --- | --- | --- |
| `AlertaDevolucion` | `Prestamo` | Aviso existente preservado |
| `AlertaProximaDevolucion` | `Prestamo` | Devolución dentro del umbral de preaviso |
| `AlertaVencimiento` | `Prestamo` | Plazo vencido con ejemplares pendientes |
| `AlertaRestriccion` | `Restriccion` | Restricción vigente |

El `idReferencia` debe existir en su entidad y pertenecer al mismo destinatario. Una restricción enlaza P10 cuando su detalle de devolución permite verificar ese préstamo y propietario. La generación usa el reloj escolar en `America/La_Paz`. El preaviso `Estrella:Alertas:DiasPreaviso` parte de 3 y admite 0 a 365 días.

Para generar, entra a P16 como Bibliotecario y usa **Generar avisos**. Puedes indicar un ID de préstamo o dejarlo vacío para procesar todos los préstamos elegibles. En **Aviso de restricción** introduce el ID de una restricción existente, en estado `Vigente` y dentro de su intervalo, y usa **Generar aviso**. Este punto de entrada publica el aviso desde CU07 cuando CU06 ya registró la restricción. Ambos formularios validan antiforgery.

La generación en Sistema confirma la publicación en el centro de avisos con la fila `Enviada`, la fecha y un intento. La transacción comprueba la identidad destinatario/tipo/entidad/ID bajo un bloqueo de aplicación en SQL Server. Los avisos `AlertaDevolucion` existentes cubren el aviso nuevo equivalente según si su creación fue anterior o posterior al vencimiento. El reenvío de Sistema solo cambia una fila si todavía está `Fallida`, incrementa el intento y registra la fecha al publicar. Si otra solicitud ya la procesó, la segunda devuelve `409`. [Bloqueos de aplicación de SQL Server](https://learn.microsoft.com/en-us/sql/relational-databases/system-stored-procedures/sp-getapplock-transact-sql).

Correo, WhatsApp y SMS requieren proveedores con resultado de entrega comprobable. Mientras estén sin configurar, el reenvío devuelve `409` y conserva los intentos, la fecha y el estado. La ejecución programada y la conexión automática con CU06 quedan como integraciones posteriores.

## Verificación de la base

- `dotnet restore GrupoEstrella.sln`, `dotnet build GrupoEstrella.sln --no-restore`, arranque del perfil HTTPS y compilación de los tres proyectos con Visual Studio 2026. MSBuild de Visual Studio también restauró y compiló la solución. El inicio por `devenv /Build` informó un fallo de restauración automática al cargar los detalles de `Estrella.Application` y terminó la compilación con los paquetes que ya había restaurado la CLI.
- P01–P16 en 1440 × 900 y 390 × 844. Inicio y cierre de sesión para los tres roles, retorno local autorizado, navegación entre pantallas, validación antiforgery, acceso directo por rol y detalle personal fuera del ámbito.
- En LocalDB se comprobaron los tres vínculos a persona, perfil y rol, y se repitió el comando de alta. Se verificaron los cuatro GET, el stock real, los filtros, la paginación, los resultados vacíos y la proyección de cantidades históricas.
- Se comprobó el rechazo de contraseñas incorrectas, usuarios desconocidos y una cuenta con `HASH_SIMULADO`. Los casos de cuenta inactiva o bloqueada, persona inactiva, perfil faltante, rol no habilitado y correo ambiguo se probaron con datos aislados. Un perfil de verificación con la conexión deshabilitada devolvió `503`.

### Verificación de CU04, CU05 y CU07

- La restauración y la compilación de `GrupoEstrella.sln` finalizaron con cero advertencias y errores. Se inició la aplicación con HTTPS y se probaron las seis pantallas en escritorio y móvil (1440 × 900 y 390 × 844), además de los siete GET de estos CU. Se usaron los tres roles de prueba y la base `GestionEscolar3Grupos` en solo lectura. La cuenta de Estudiante mostró los estados vacíos en P10 y P15.
- En una base aislada de LocalDB se comprobó la propiedad de los préstamos y avisos, el enlace de P13 a P11 con recurso y fechas, y el enlace de P15 al detalle propio de P10. Los datos de prueba incluyeron un préstamo con varios recursos, una devolución parcial con pérdida, un recurso sin uso y un recurso en `Baja` con historial.
- La misma base aislada permitió comprobar el marcado individual y masivo por API y desde P15, el reintento de marcado, el contador de la barra superior, el aislamiento de avisos ajenos y de otros módulos, el rechazo de reenvío por Director y el reenvío indisponible de canales sin proveedor. La generación repetida y concurrente guardó un aviso por evento. Dos reenvíos internos concurrentes dieron un `200` y un `409`, con un solo incremento de intentos.
- Se verificaron las respuestas `401`, `403`, `404` y `409`, la validación de filtros, la protección antiforgery y la respuesta JSON `503` con una sesión válida y la conexión deshabilitada.

## Flujo de equipo

La integración se realiza en `GrupoEstrella_Main`. Cada responsable trabaja en la rama de la tabla, creada desde la base actualizada, y abre un solo PR hacia `GrupoEstrella_Main` con sus CU. Matias Andres Villafuerte Ruiz implementa juntos CU04, CU05 y CU07 en `GrupoEstrella_MatiasVillafuerte`. Al publicar la rama de trabajo, comprueba primero sus referencias en `origin` y respeta las protecciones del repositorio.

| CU | Rama |
| --- | --- |
| CU01 | `GrupoEstrella_FabioGorena` |
| CU02 | `GrupoEstrella_DilanaRomero` |
| CU03, CU06 | `GrupoEstrella_MarianaOlguin` |
| CU04, CU05 y CU07 | `GrupoEstrella_MatiasVillafuerte` |


Coordina los cambios a los contratos, al esquema DB-first y a los componentes compartidos antes de tocar esos archivos. Excluye credenciales, datos personales, adjuntos de referencia y archivos de VS, `bin` y `obj` de los commits.
