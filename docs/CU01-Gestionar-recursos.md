# CU01 · Gestionar recursos
Responsable: Fabio Mateo Gorena Orellana. Equipo Estrella.

## Objetivo y actores
El Bibliotecario registra libros y materiales didácticos, los consulta, los modifica y controla su cantidad, estado y disponibilidad. El Director consulta el inventario, las fichas y los ejemplares sin modificarlos.

## Precondiciones
Sesión activa con rol Bibliotecario (escritura) o Director (consulta). Para material didáctico con materia, la materia debe existir y estar activa.

## Flujo principal (registrar recurso)
1. El Bibliotecario abre P03 (`/Estrella/Recursos`) y pulsa **Registrar recurso**.
2. El sistema muestra P04 con la información general y los datos del tipo seleccionado.
3. El Bibliotecario ingresa código, tipo, nombre, descripción, cantidad de ejemplares, ubicación y los datos propios del tipo (autor, ISBN, editorial y año para un libro; materia, formato y nivel para un material).
4. Pulsa **Guardar recurso**.
5. El sistema valida campos obligatorios, longitudes, que la cantidad sea un entero entre 0 y 200 y que el código no esté registrado.
6. El sistema registra `Recurso`, su ficha `Libro` o `MaterialDidactico` y un `Ejemplar` por unidad (`CODIGO-01`, `CODIGO-02`…), todo en una transacción, y deja constancia en `Auditoria`.
7. Muestra la confirmación y la ficha con la disponibilidad calculada por `vw_RecursoDisponibilidad`.

## Flujos alternativos
- **A1 · Datos inválidos o código duplicado:** se señalan los campos con error y no se guarda nada.
- **A2 · Consultar recursos:** P03 lista los recursos con búsqueda por código, nombre, autor o ubicación y filtros por tipo, estado y existencias. P04 muestra la ficha y los ejemplares.
- **A3 · Modificar recurso:** desde P03 se abre el recurso, se cambian los datos y se guarda. El tipo no cambia después del registro. Cada campo modificado queda en `Auditoria` con su valor anterior y nuevo.
- **A4 · Cambiar estado o dar de baja:** el estado manual puede ser Disponible, En reparación, Dañado o Baja. La baja exige motivo y se rechaza si hay ejemplares en préstamo o solicitudes pendientes o aprobadas sin entregar. Un recurso de baja sale del catálogo y conserva su historial. Se puede reactivar.
- **A5 · Controlar cantidad:** se agregan ejemplares (1 a 200 por operación) y se cambia el estado de cada uno (Disponible, En reparación, Dañado, Perdido o Baja). Un ejemplar en un préstamo abierto no se modifica: su estado cambia con la devolución (CU03). Nunca se borran ejemplares; la baja los excluye del total.

## Postcondiciones
El recurso queda registrado o actualizado, con cantidad total y disponible al día en `vw_RecursoDisponibilidad`, y cada operación queda registrada en `Auditoria` con el usuario de la sesión.

## Implementación
| Capa | Archivo | Responsabilidad |
| --- | --- | --- |
| Application | `Recursos/ControlRecurso.cs` | Validación, reglas de negocio y generación de códigos de inventario |
| Infrastructure | `Datos/EscrituraRecursosSql.cs` | Transacción serializable con `sp_getapplock` (`Estrella.CU01`), escrituras EF Core y auditoría |
| Web | `Pages/Estrella/Recursos/Formulario.cshtml(.cs)` | P04: alta, modificación, estado y ejemplares |
| Web | `Pages/Estrella/Recursos/Index.cshtml` | P03: acceso a registrar y modificar |
| Web | `Controllers/Api/RecursosController.cs` | Contratos HTTP del CU01 |

## Contratos HTTP
Prefijo `/api/estrella`. Las escrituras exigen el encabezado `X-CSRF-TOKEN` con el token antiforgery.

| Método y ruta | Rol | Éxito |
| --- | --- | --- |
| `POST /recursos` | B | 201 con la ficha creada |
| `PUT /recursos/{id}` | B | 200 con la ficha modificada |
| `PATCH /recursos/{id}/estado` | B | 204 |
| `GET /recursos/{id}/ejemplares?estado=&pagina=&tamanoPagina=` | D/B | 200 paginado (1 a 100 por página) |
| `POST /recursos/{id}/ejemplares` | B | 201 con mensaje y disponibilidad |
| `PATCH /recursos/{id}/ejemplares/{idEjemplar}/estado` | B | 204 |

Alta de libro:
```json
{"codigo":"LIB-010","nombre":"Atlas de Bolivia","tipo":"Libro","descripcion":null,"ubicacion":"Estante A-2",
 "cantidad":3,"libro":{"autor":"IGM","isbn":"978-99954-0-000-0","editorial":"IGM","anioPublicacion":2020}}
```
Alta de material: `"tipo":"MaterialDidactico"` con `"materialDidactico":{"idMateria":3,"formato":"Equipo","nivel":"Secundaria"}`.
Estado: `{"estado":"Baja","motivo":"Ejemplares deteriorados"}`. Ejemplares: `{"cantidad":2}`.

Errores: `400` datos inválidos (`ValidationProblemDetails` con claves como `codigo` o `libro.autor`), `403` rol, `404` recurso o ejemplar inexistente, `409` baja con préstamos o solicitudes abiertas, ejemplar en préstamo o inventario ocupado, `503` SQL no disponible.

## Pruebas manuales sugeridas
1. Bibliotecario: registrar `LIB-010` con 3 ejemplares → P04 muestra 3 de 3 disponibles y la tabla `LIB-010-01` a `LIB-010-03`.
2. Repetir el código `LIB-010` → error en el campo código.
3. Registrar un material sin materia y con nivel Secundaria → se guarda; con materia inexistente por API → 400.
4. Modificar el nombre de `LIB-001` → `Auditoria` tiene una fila `Modificar` con el valor anterior y el nuevo.
5. Dar de baja `LIB-001` (tiene `LIB-001-01` en un préstamo vencido) → 409. Dar de baja `LIB-002` con motivo → sale del catálogo (P05).
6. Cambiar `MD-001-02` de Dañado a Disponible → la disponibilidad de `MD-001` pasa de 1 a 2.
7. Director: P04 muestra la ficha y los ejemplares sin formularios; un POST directo devuelve 403.

```sql
SELECT TOP 20 * FROM Auditoria WHERE entidad IN (N'Recurso', N'Ejemplar') ORDER BY idAuditoria DESC;
SELECT * FROM vw_RecursoDisponibilidad ORDER BY codigo;
```
