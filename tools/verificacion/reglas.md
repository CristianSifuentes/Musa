# Registro de reglas y adversarios

Cada regla de negocio o de plataforma (`R-…`) y cada caso adversario (`A-…`) tiene un identificador, y al menos una prueba
lo cita en su nombre (con `_` en lugar de `-`: `R-sin-datos-de-pago` → `R_sin_datos_de_pago_…`). Lo verifica
`tools/verificacion/reglas.sh`, dentro de `verificar.sh` (estación 6, sección 6).

**Estado:** `activa` exige al menos una prueba (falla si no la hay). `pendiente` es una regla firmada de un paso futuro: se
lista, no falla, y pasa a `activa` en el commit del paso que la construye.

| Identificador | Regla | Origen | Paso | Estado |
|---|---|---|---|---|
| R-sin-datos-de-pago | Los datos de pago no se guardan, no viajan y no vuelven | D13, spec §10 | 1 | activa |
| R-sobre-v2 | El sobre lleva Version y Traceparent opcionales, compatible en los dos sentidos | Anexo de contratos | 3.1 | activa |
| R-contratos | Un contrato no cambia sin versionarse (tipo, campos, cabecera Type) | D10 | 3.2 | activa |
| R-inbox | Primero el efecto, después la marca; cada consumer con su memoria | D6 | 3.3 | activa |
| A-mensaje-repetido | Dos entregas del mismo mensaje, un solo efecto | Estación 6 §4 | 3.3 | activa |
| R-outbox | Se publica en orden, se marca solo lo confirmado, nada se salta ni se pierde | D6, D21 | 3.4 | activa |
| R-trazas | El consumer continúa la traza que recibe | D12 | 3.4b | activa |
| R-reintentos | Un handler que falla se reintenta 5 veces y luego va a la cola de muertos | Spec §7 | 3.5 | activa |
| A-version-desconocida | Un mensaje ilegible (tipo o versión desconocidos) va a la cola de muertos sin bloquear la cola | Estación 6 §4 | 3.5 | activa |
| R-codigo-precio-stock | Código de producto único; precio y stock ≥ 0 | Spec §4 | 4 | activa |
| R-reserva-atomica | Reservar todas las líneas o ninguna, idempotente por OrderId | D5 | 4 | activa |
| R-reserva-vence | Una reserva sin confirmar vence a los 15 minutos | Anexo, saga | 4 | activa |
| A-ultima-unidad | Dos compradores por la última unidad: uno gana, el otro 409 | Estación 6 §4 | 4 | activa |
| R-emails-unicos | Email de cliente y de empleado bien formado y único (409 si se repite) | Spec §4 | 5 | activa |
| R-datos-de-cliente | Nombre, apellido, ciudad, país y tipo obligatorios | Spec §4 | 5 | activa |
| R-codigo-de-pais | Código de país ISO de 2 letras mayúsculas, único | Spec §4 | 5 | activa |
| R-datos-de-empleado | La fecha de ingreso no es futura | Spec §4 | 5 | activa |
| R-copias-locales | Lo ajeno llega a la copia local por eventos, sin preguntar al dueño | D4 | 6.1 | activa |
| R-pais-conocido | Un cliente solo se registra en un país que la copia de Organization conoce | D4, spec §4 | 6.1 | activa |
| R-id-de-pedido | El OrderId entero y el Guid del event store van y vuelven; uno de Orders no se confunde | D8 | 6.2 | activa |
| A-reserva-vence-al-confirmar | Vencer y confirmar son excluyentes (ReservationLost) | Estación 6 §5 | 6.4 | activa |
| R-mostrador-o-en-linea | Sucursal y empleado los dos o ninguno; en línea, dirección completa | D15 | 6.2 | activa |
| R-total-suma-lineas | El total de un pedido nuevo es la suma de sus líneas | D16 | 6.2 | activa |
| R-estados-en-orden | Created → Paid → Dispatched → Completed, sin saltos | D14, spec §4 | 6.3 | activa |
| R-cancelar-antes-de-despacho | Cancelar solo desde Created o Paid; devuelve el stock | Spec §4 | 6.4 | activa |
| R-despachar-con-guia | Despachar exige el número de guía | Spec §5 | 6.3 | activa |
| A-idempotency-key-repetida | La misma Idempotency-Key devuelve el mismo pedido | Estación 6 §4 | 6.2 | activa |
| A-idempotency-key-24h | Una clave reusada después de 24 h crea un pedido nuevo | Estación 6 §4 | 6.2 | activa |
| A-tarjeta-en-notas | Una tarjeta escondida en Notes no se guarda | Estación 6 §4 | 6.2 | activa |
| R-cadena-de-conexion-en-cache | Cada contexto (SQL Server, MySQL y MongoDB) pide su cadena a Consul y a Vault como mucho una vez cada 5 minutos por proceso; un fallo no se guarda y una contraseña rotada se recoge al caducar | D25, D26, escenario C1 | Carga | activa |
| R-reserva-liberada-al-rendirse | Si Sales se rinde al reservar (sin respuesta o 5xx de Catalog), pide liberar la reserva antes de responder 503; con 409 o 400 no libera nada | D27, escenario C1 | Carga | activa |
| R-maestro-retirado | Lo retirado no se acepta en un alta ni al cambiar la referencia; lo que ya lo usaba sigue siendo válido. Retirar no borra y se puede deshacer | D28, escenario W3 | Musa Web 1 | activa |
| R-lista-paginada | Una lista paginada respeta el máximo de 100, su total es exacto y recorrer sus páginas no repite ni salta filas | D30 | Musa Web 1 | activa |
| R-datos-de-tipo | Un tipo de cliente tiene nombre (≤ 30) y descripción opcional (≤ 255) | Esquema de SQLDeep | Musa Web 1 | activa |
| R-reactivado-se-vende | Un producto reactivado vuelve a poder pedirse cuando su evento llega a Sales | D28 | Musa Web 1 | activa |
| R-motivo-visible | Un pedido cancelado o fallido devuelve su motivo | Musa Web, estación 2 | Musa Web 1 | activa |
| R-ajuste-atomico | Los ajustes de stock simultáneos se suman todos, no pisan las reservas y nunca dejan un negativo | D32, D5 | Musa Web 4 | activa |
| R-motivo-del-ajuste | Cada ajuste manual aceptado deja su motivo, con el stock anterior y el nuevo; uno rechazado no deja nada | D33, spec §5 | Musa Web | activa |
| R-puerta-exterior | Desde fuera de la Mac solo existen la web, /health y las cuatro APIs que usa; lo demás es 404 o la página | D34, escenario T2 | Túnel | activa |
| R-coleccion | La tienda enseña y vende solo las piezas de su colección; un producto de fuera responde como si no existiera | D36, D38, D40 | Tienda 2 | activa |
| R-compra-de-invitado | Comprar es una sola petición: repetirla con la misma clave da el mismo pedido, un correo conocido no falla ni revela datos, y nunca se vende a un precio distinto del que se vio | D38, escenarios O2 y O3 | Tienda 3 | activa |
| R-seguimiento-propio | Sin la firma correcta, un pedido ajeno responde igual que uno inexistente; el seguimiento no muestra el correo ni la calle | D39 | Tienda 3 | activa |
| R-puerta-de-la-tienda | Con el código de comprador solo existen la tienda y /api/shop; si falta un código o los dos son iguales, la tienda está cerrada | D37, escenario O4 | Tienda 2 | activa |
| R-codigo-de-acceso | Desde fuera no se ve nada sin el código; si no hay código, la puerta está cerrada; cambiarlo echa a todos | D35 | Nube | activa |
| R-vista-por-version | Un aviso viejo, repetido o en desorden nunca pisa una ficha más nueva del catálogo | D57, escenario Q5 | CQRS 4 | activa |
| R-vender-decide-write | Comprar nunca pregunta a la vista de lectura: precio y stock los decide Catalog.Api.Write | D58, escenario Q6 | CQRS 5 | activa |
| R-lectura-con-respaldo | Si Catalog.Api.Read no responde o su vista no está completa, la tienda se ve igual, leyendo de Write | D59, escenario Q2 | CQRS 5 | activa |
