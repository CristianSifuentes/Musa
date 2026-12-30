# Probar Musa a mano: Postman, Newman o Swagger

Requiere el sistema levantado: `tools/verificacion/levantar.sh`. Los certificados HTTPS son de desarrollo.

## Postman

1. **Import** → `tools/postman/Musa.postman_collection.json`.
2. **Settings → General → SSL certificate verification: OFF** (certificados de desarrollo de localhost).
3. Abre la colección → **Run**. Corre en orden las tres carpetas; cada petición tiene sus pruebas y guarda los ids que usa la siguiente.

| Carpeta | Qué demuestra |
|---|---|
| 1 · Pedido de punta a punta | Crear un producto en Catalog, esperar a que llegue a la copia de Sales, crear el pedido por el gateway con `Idempotency-Key`, repetirlo sin vender dos veces, ver bajar el stock, pagar, despachar (sin guía es 400), completar y no poder cancelar un completado (409) |
| 2 · Cancelar devuelve el stock | Un pedido cancelado devuelve su stock en Catalog por el evento `OrderCancelled` |
| 3 · Reglas y límites | Sin `Idempotency-Key` es 400; un producto que Sales no conoce es 404; la reserva no está en el gateway (404); las rutas viejas responden con `Deprecation` |

Las dos esperas (copia de Sales y stock devuelto) reintentan cada segundo hasta 20 veces: los eventos tardan un momento en llegar.

Variables de la colección: `gateway` (https://localhost:7283) y `sales` (https://localhost:60350; solo para ver las copias locales, que nunca se exponen en el gateway).

## Newman (sin abrir Postman)

```bash
npx -y newman@6 run tools/postman/Musa.postman_collection.json --insecure
```

Resultado esperado: 0 fallas en las 24 comprobaciones.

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

Para regenerar la colección tras cambiar rutas: `python3 tools/postman/generar.py tools/postman/Musa.postman_collection.json`.
