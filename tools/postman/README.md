# Probar Musa a mano: Postman, Newman o Swagger

Requiere el sistema levantado: `tools/verificacion/levantar.sh`. Los certificados HTTPS son de desarrollo.

## Postman

1. **Import** → `tools/postman/Musa.postman_collection.json` («Musa · todos los flujos»).
2. **Settings → General → SSL certificate verification: OFF** (certificados de desarrollo de localhost).
3. Abre la colección → **Run**, con las carpetas **en orden**: Sales usa el producto que crea Catalog y el cliente, la sucursal y el empleado que crea Organization. Cada petición tiene sus pruebas y guarda los ids que usan las siguientes.

| Carpeta | Qué recorre |
|---|---|
| 0 · Salud | `/health` de los 13 servicios |
| 1 · Catalog | Leer productos y categorías; crear una categoría y un producto; código repetido (409); editar; precio negativo (400); cambiar precio y ajustar stock; ver llegar el producto y su precio a la copia local de Sales |
| 2 · Catalog: reservas | Reservar (201), repetir la misma reserva (200), sin stock (409), liberar (204) y ver volver el stock; retirar un producto; la reserva no está en ningún gateway (404) |
| 3 · Customers y Organization | Leer países, sucursales, empleados, tipos de cliente y clientes; crear un país, editarlo y registrar un cliente en él cuando el país llega a la copia de Customers; email repetido (409); país inexistente (400); editar el cliente; abrir y editar una sucursal; contratar y editar un empleado; ver llegar el cliente a la copia de Sales |
| 4 · Sales | Pedido de mostrador por el gateway con `Idempotency-Key`; repetirlo sin vender dos veces; ver bajar el stock; pedido en línea del cliente nuevo (la tarjeta escrita en las notas no se guarda); pedido con la sucursal y el empleado nuevos; las reglas (mostrador a medias, en línea sin dirección, sin clave, producto desconocido, sin stock); el ciclo pagar → despachar → completar con sus 409 y 400; cancelar y ver volver el stock |
| 5 · Servicios del curso | Products (MySQL → vista en Mongo, editar sin perder stock ni precio), Orders (event sourcing, sin guardar la tarjeta, estados hasta Completed, 404), sus rutas viejas con `Deprecation`, suscripciones por el gateway y directas, baja y email |
| 6 · Gateway privado | Sin API key y con una falsa (401), con la válida (200), `reports/` → Orders, *rate limiting* (2 por hora, luego 429) y que las copias de Sales no están en el gateway |

96 peticiones y 113 comprobaciones. Las esperas de eventos (copias locales, stock devuelto, vista de lectura) reintentan cada segundo hasta 20 veces. Se puede correr muchas veces seguidas: las altas usan datos únicos por corrida, y el código de país (2 letras) se reintenta si ya existe.

Variables de la colección: la URL de cada servicio y de los dos gateways, y `apiKey` del gateway privado (credencial de desarrollo).

## Newman (sin abrir Postman)

```bash
npx -y newman@6 run tools/postman/Musa.postman_collection.json --insecure
```

Resultado esperado: 0 fallas en las 113 comprobaciones.

## Swagger

Cada servicio tiene su Swagger en `/swagger`:

| Servicio | Swagger |
|---|---|
| Sales | https://localhost:60350/swagger |
| Catalog | https://localhost:60330/swagger |
| Customers + Organization | https://localhost:60340/swagger |
| Gateway público | https://localhost:7283/swagger (solo `/` y `/subscribe`; las rutas que reenvía a los servicios no aparecen) |

Un pedido desde Swagger, en orden:

1. **Catalog** → `POST /api/catalog/products` con `{"productCode":"SW-1","name":"Prueba","categoryId":1,"price":100,"stock":5}`. Anota el `productId`.
2. **Sales** → `GET /api/sales/copies/products/{id}` hasta que responda 200 (unos segundos).
3. **Sales** → `POST /api/sales/orders`, con la cabecera **Idempotency-Key** (cualquier texto, por ejemplo `prueba-1`) y `{"customerId":2,"branchId":1,"employeeId":1,"lines":[{"productId":<el id>,"quantity":1}]}`. Anota el `orderId`.
4. **Sales** → `POST /api/sales/orders/{id}/pay`, luego `/dispatch` con `{"trackingNumber":"G-1"}` y `/complete`.
5. **Sales** → `GET /api/sales/orders/{id}`: `status` es `Completed`.

Para regenerar la colección tras cambiar rutas o reglas: `python3 tools/postman/generar.py tools/postman/Musa.postman_collection.json`.
