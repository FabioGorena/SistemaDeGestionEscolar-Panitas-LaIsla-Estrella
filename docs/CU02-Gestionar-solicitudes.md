# CU02 · Gestionar solicitudes
Responsable: Dilana Romero. Equipo Estrella.

## Objetivo y actores
El estudiante o docente solicita libros y materiales para sala, aula o domicilio. El bibliotecario registra solicitudes presenciales en nombre de ambos, revisa la bandeja y resuelve cada solicitud.

## Precondiciones
Sesión activa con el rol correspondiente, solicitante registrado y recurso habilitado en el catálogo.

## Flujo principal
1. El solicitante abre el catálogo y selecciona un recurso. Para atención presencial el bibliotecario selecciona además al beneficiario.
2. Indica cantidad, modalidad, inicio y fin. En domicilio el fin es la devolución prevista.
3. El sistema valida los datos y registra la solicitud pendiente, visible en Mis solicitudes y en la bandeja del bibliotecario.
4. El bibliotecario revisa el recurso, el solicitante y el intervalo de uso.
5. Al aprobar, el sistema verifica las restricciones y las unidades disponibles en el intervalo. Registra la cantidad aprobada, el responsable y una notificación.
6. El solicitante consulta la respuesta desde su cuenta.

## Alternativas y postcondiciones
- Un formulario inválido muestra los campos a corregir.
- Si faltan unidades o hay una restricción, la solicitud queda pendiente para su revisión.
- El rechazo exige motivo, informa al solicitante y no reserva ejemplares.
- Una decisión previa impide volver a resolver la solicitud.
- Una aprobación reserva la cantidad para el período indicado. La entrega y la devolución física pertenecen a sus respectivos flujos.
- Si falla la transacción, se revierten la decisión y su notificación.
