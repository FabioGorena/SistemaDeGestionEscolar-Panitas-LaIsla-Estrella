# SistemaDeGestionEscolar-Panitas-LaIsla-Estrella

## Grupo Panitas · Rodolfo Jiménez — CU07 y CU08

Módulo 2 (Gestión de inscripciones), rama `GrupoPanitas_RodolfoJimenez`. Aplicación ASP.NET Core Razor Pages (.NET 10) sobre SQL Server.

| Caso de uso | Pantallas (Stitch) | Ruta |
| --- | --- | --- |
| CU07 Anular / cancelar inscripción | Lista de inscripciones · INS-CU07-P25 | `/Inscripciones` · `/Inscripciones/Anular/{id}` |
| CU08 Registrar retiro de estudiante | INS-CU08-P27 historial · INS-CU08-P26 formulario | `/Retiros` · `/Retiros/Registrar` · `/Retiros/Detalle/{id}` |

### Base de datos

1. Ejecutar `database/01_GestionEscolar_3Grupos_SQLServer.sql` (crea `GestionEscolar3Grupos` con las tablas de los 3 grupos, vistas y los procedimientos `sp_AnularInscripcion` y `sp_RegistrarRetiro`). **Atención:** si la base ya existe, el script la elimina y la vuelve a crear.
2. Ejecutar `database/02_DatosPrueba_CU07_CU08.sql`: agrega inscripciones de la gestión 2027 (sus clases inician el 01/02/2027), que son las únicas que se pueden anular hoy, e historial de comportamiento para probar el retiro.

Desde la terminal (la opción `-I` es necesaria por los índices filtrados):

```powershell
sqlcmd -S localhost -E -C -I -f 65001 -i database/01_GestionEscolar_3Grupos_SQLServer.sql
sqlcmd -S localhost -E -C -I -f 65001 -i database/02_DatosPrueba_CU07_CU08.sql
```

En SSMS basta con abrir y ejecutar cada script.

### Ejecutar

La cadena de conexión está en `SistemaDeGestionEscolar/appsettings.json` (`ConnectionStrings:GestionEscolar`): instancia `localhost` con autenticación de Windows. Para otra instancia, cambiar `Server=` o definir la variable `ConnectionStrings__GestionEscolar`.

```powershell
dotnet run --project SistemaDeGestionEscolar --launch-profile http
```

Abrir `http://localhost:5206`.

### Estructura (según el diagrama de clases)

- `Models/` — `Estudiante`, `GestionAcademica`, `Inscripcion`, `Retiro`, `Nota`, `Comportamiento` y las enumeraciones.
- `Controllers/` — «control» `InscripcionesController` (CU07) y `RetirosController` (CU08): reglas del caso de uso.
- `Data/` — acceso a SQL Server con ADO.NET (`Microsoft.Data.SqlClient`), consultas parametrizadas y los procedimientos almacenados.
- `Pages/Inscripciones` y `Pages/Retiros` — vistas `IndexInscripcionesView`, `AnularInscripcionView`, `IndexRetirosView`, `RegistrarRetiroView`.

### Reglas implementadas

- **CU07:** solo se anula una inscripción Pendiente o Activa y antes de la fecha de inicio de clases de su gestión (si no, se indica usar Registrar retiro). Exige causal, detalle y confirmación; guarda motivo y fecha de anulación, libera el cupo y registra la auditoría.
- **CU08:** solo se retira a un estudiante con inscripción Activa. Diferencia retiro definitivo y traslado (el traslado exige la unidad educativa de destino). Pide confirmación, conserva las notas, elimina el historial de comportamiento, cambia el estado del estudiante (Retirado / Trasladado) y de la inscripción (Retirada), emite la constancia `RET-xxxxx` y registra la auditoría, todo en una transacción.
- El inicio de sesión pertenece al módulo de Seguridad: mientras no exista, el usuario que opera se toma de `Sesion:IdUsuario` en `appsettings.json` (1 = Directora General en los datos de prueba).
