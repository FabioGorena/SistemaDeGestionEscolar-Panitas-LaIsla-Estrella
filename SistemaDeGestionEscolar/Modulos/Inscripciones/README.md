# Módulo 2: Gestión de inscripciones · CU05 y CU06

Responsable: **Cristhian Bullain** (Grupo Panitas).

| Caso de uso | Páginas | Controlador |
| --- | --- | --- |
| CU05 Registrar inscripción de estudiante | `/Inscripciones/Registrar`, `/Inscripciones/Constancia/{id}` | `ControladorRegistrarInscripcion` |
| CU06 Modificar inscripción | `/Inscripciones/Buscar`, `/Inscripciones/Modificar/{id}`, `/Inscripciones/Historial/{id}` | `ControladorModificarInscripcion` |

## Estructura

```
Modulos/Inscripciones/
  Models/Modelos.cs              Estudiante, Inscripcion, Paralelo, Tutor, Constancia, HistorialModificacion
  Data/BaseDatosInscripciones.cs Conexión y utilidades ADO.NET (Microsoft.Data.SqlClient)
  Data/InscripcionesRepositorio.cs Catálogos, cupos, paralelos alternativos y constancias
  Controllers/                   Controladores «control» del diagrama de clases y OperadorActual
  ModuloInscripciones.cs         Crea los controladores a partir de IConfiguration
Pages/Inscripciones/             Vistas Razor (Registrar, Constancia, Buscar, Modificar, Historial)
wwwroot/css/inscripciones/, wwwroot/js/inscripciones/
```

Para que la integración de ramas no tenga conflictos, el módulo **no modifica `Program.cs` ni
`_Layout.cshtml`**: las páginas reciben `IConfiguration` (siempre disponible) y crean sus
controladores con `ModuloInscripciones`, y los estilos propios (prefijo `.insc`) no dependen de
Bootstrap. Los únicos archivos compartidos que cambian son `SistemaDeGestionEscolar.csproj`
(paquete `Microsoft.Data.SqlClient` 8.0.0) y `appsettings.json` (cadena `GestionEscolar` y
`Sesion:IdUsuario`), con exactamente el mismo contenido que la rama de CU07/CU08.

Al unir las ramas, agregar al menú del layout los enlaces `/Inscripciones/Registrar`
(«Registrar inscripción») y `/Inscripciones/Buscar` («Modificar inscripción»).

Prueba de integración (6/12/2026): esta rama se une sin conflictos con `GrupoPanitas_RodolfoJimenez`
y el resultado compila. Con `GrupoPanitas_FabrizioMendoza` hay los mismos conflictos de
`.csproj` y `appsettings.json` que ya existen entre Rodolfo y Fabrizio (ambos agregan líneas en el
mismo lugar). Al resolverlos, conservar todos los paquetes y cadenas de conexión pero **quitar
`System.Security.Cryptography.Pkcs` 9.0.21**: `Microsoft.Data.SqlClient` 8.0.0 ya trae la 10.0.15 y
dejar la 9.0.21 produce el error NU1605 (bajada de versión). Así la solución compila sin advertencias.

## Configuración

1. Crear la base compartida `GestionEscolar3Grupos` con el script SQL del equipo
   (con `sqlcmd` usar la opción `-I`). El script borra y recrea la base.
2. Ajustar `ConnectionStrings:GestionEscolar` en `appsettings.json` si el servidor no es `localhost`.
3. `Sesion:IdUsuario` indica el usuario que opera mientras no exista inicio de sesión. Debe ser
   personal activo de tipo Administrativo o Directivo (en los datos de prueba: 1, 2 o 7).

## Reglas implementadas

**CU05**
- Validación de datos obligatorios, largos máximos, fecha de nacimiento no futura y pago no negativo.
- «Verificar CI»: si el estudiante ya existe se cargan sus datos; si es nuevo se pide el código RUDE
  (obligatorio en el esquema).
- Verificación de cupo dentro de una transacción serializable (dos registros simultáneos no superan
  el cupo). Si no hay cupo se muestran los paralelos alternativos del mismo curso con cupo libre.
- Una sola inscripción vigente (Pendiente o Activa) por estudiante y gestión.
- La inscripción se crea en estado Pendiente, se audita y se emite la constancia imprimible.

**CU06**
- Búsqueda por CI o número de inscripción; mensaje cuando no se encuentra.
- Solo se modifican inscripciones Pendientes o Activas de gestiones abiertas.
- Cambio de paralelo dentro del mismo curso con verificación de cupo y de horario (bloques dentro
  del turno y sin choque con otra inscripción vigente); si falla se sugieren alternativas.
- Actualización de datos personales y del tutor principal vinculado.
- Todo se guarda en una transacción: una fila de `Auditoria` por campo modificado (historial con
  usuario, fecha, valor anterior y nuevo), constancia de modificación y notificación pendiente en
  `Notificacion` para el tutor (o para el estudiante si no tiene tutor). Cancelar no guarda nada.

## Pendiente de coordinar con el equipo

- Inicio de sesión real: cambiar solo `OperadorActual`.
- Envío real de notificaciones (hoy quedan en estado Pendiente con canal Sistema).
- Paso de inscripción Pendiente a Activa (pago/documentación) no está definido en los CU.
