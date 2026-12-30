# Genera la colección de Postman con TODOS los flujos de Musa:
#   python3 tools/postman/generar.py tools/postman/Musa.postman_collection.json
# Fuente de verdad de cuerpos y códigos esperados: tools/verificacion/flujos.sh. Cada petición lleva sus pruebas; las que
# esperan un evento (copias locales, stock devuelto) reintentan cada segundo. Se puede correr muchas veces seguidas: las
# altas usan datos únicos por corrida.
import json, re, sys

def req(nombre, metodo, url, cuerpo=None, cabeceras=(), pruebas="", antes="", descripcion=""):
    r = {"name": nombre, "request": {"method": metodo, "header": [{"key": k, "value": v} for k, v in cabeceras],
                                    "url": url, "description": descripcion}}
    if cuerpo is not None:
        r["request"]["header"].append({"key": "Content-Type", "value": "application/json"})
        raw = json.dumps(cuerpo, ensure_ascii=False, indent=2)
        raw = re.sub(r'"\{\{n:(\w+)\}\}"', r"{{\1}}", raw)   # «{{n:x}}» → {{x}} sin comillas: un número
        r["request"]["body"] = {"mode": "raw", "raw": raw, "options": {"raw": {"language": "json"}}}
    ev = []
    if antes: ev.append({"listen": "prerequest", "script": {"type": "text/javascript", "exec": antes.strip().splitlines()}})
    if pruebas: ev.append({"listen": "test", "script": {"type": "text/javascript", "exec": pruebas.strip().splitlines()}})
    if ev: r["event"] = ev
    return r

def codigo(c, texto=None):
    return f'pm.test("{texto or c}", () => pm.response.to.have.status({c}));'

def guardar(var, expr):
    return f'pm.collectionVariables.set("{var}", {expr});'

def reintentar(condicion, mensaje, maximo=20, despues=""):
    """Repite la misma petición cada segundo hasta que se cumpla la condición (los eventos tardan un momento)."""
    return f"""
const n = Number(pm.collectionVariables.get("intentos") || 0);
const listo = (() => {{ try {{ return {condicion}; }} catch (e) {{ return false; }} }})();
if (!listo && n < {maximo}) {{
  pm.collectionVariables.set("intentos", n + 1);
  setTimeout(() => {{}}, 1000);
  pm.execution.setNextRequest(pm.info.requestName);
}} else {{
  pm.collectionVariables.set("intentos", 0);
  pm.test("{mensaje}", () => pm.expect(listo, "no ocurrió tras {maximo} intentos").to.be.true);
  {despues}
}}"""

G, PRIV = "{{gateway}}", "{{gatewayPrivado}}"
CAT, CUS, SAL = "{{catalog}}", "{{customers}}", "{{sales}}"
PW, PR, ORD, SUB, EMA = "{{productsWrite}}", "{{productsRead}}", "{{orders}}", "{{subscriptions}}", "{{emails}}"
KEY = ("apiKey", "{{apiKey}}")
# Corto a propósito: el código de producto admite 20 caracteres («PM-» + 11). Tiempo en base 36 + 3 al azar.
UNICO = 'pm.collectionVariables.set("unico", Date.now().toString(36) + Math.random().toString(36).slice(2, 5));'
CLAVE = 'pm.collectionVariables.set("idempotencyKey", "postman-" + pm.variables.replaceIn("{{$guid}}"));'
OK2 = 'pm.test("2xx", () => pm.expect(pm.response.code).to.be.within(200, 204));'

SERVICIOS = [("Products.Api.Write", "productsWrite"), ("Products.Api.Read", "productsRead"), ("Products.Consumer", "productsConsumer"),
             ("Orders", "orders"), ("Orders.Consumer", "ordersConsumer"), ("Subscriptions", "subscriptions"),
             ("Subscriptions.Consumer", "subscriptionsConsumer"), ("Emails", "emails"), ("API.Public", "gateway"),
             ("API.Private", "gatewayPrivado"), ("Catalog", "catalog"), ("Customers", "customers"), ("Sales", "sales")]

salud = [req(f"{n} /health", "GET", f"{{{{{v}}}}}/health", pruebas=codigo(200, "Healthy (200)")) for n, v in SERVICIOS]

catalogo = [
    req("Leer los productos (los de SQLDeep)", "GET", f"{G}/api/catalog/products",
        pruebas=codigo(200) + '\npm.test("al menos 39 productos", () => pm.expect(pm.response.json().length).to.be.at.least(39));'),
    req("Leer las categorías", "GET", f"{G}/api/catalog/categories",
        pruebas=codigo(200) + '\npm.test("al menos 8 categorías", () => pm.expect(pm.response.json().length).to.be.at.least(8));'),
    req("Crear una categoría", "POST", f"{G}/api/catalog/categories", {"name": "Postman {{unico}}", "description": "Creada desde Postman"},
        antes=UNICO, pruebas=codigo(201) + "\n" + guardar("categoryId", "pm.response.json().categoryId")),
    req("Crear un producto en esa categoría", "POST", f"{G}/api/catalog/products",
        {"productCode": "PM-{{unico}}", "name": "Postman {{unico}}", "categoryId": "{{n:categoryId}}", "price": 150.5, "stock": 10,
         "description": "Creado desde Postman"},
        pruebas=codigo(201) + "\n" + guardar("productId", "pm.response.json().productId") + "\n" + guardar("productCode", "pm.response.json().productCode"),
        descripcion="Catalog lo guarda y publica ProductCreated por su outbox: llega a la copia local de Sales."),
    req("Código de producto repetido (409)", "POST", f"{G}/api/catalog/products",
        {"productCode": "{{productCode}}", "name": "Repetido", "categoryId": 1, "price": 1, "stock": 1}, pruebas=codigo(409)),
    req("Editar los detalles del producto", "PUT", f"{G}/api/catalog/products/{{{{productId}}}}",
        {"productCode": "{{productCode}}", "name": "Postman {{unico}} (editado)", "categoryId": "{{n:categoryId}}", "description": "Editado"},
        pruebas=OK2),
    req("Precio negativo (400)", "PUT", f"{G}/api/catalog/products/{{{{productId}}}}/price", {"price": -1}, pruebas=codigo(400)),
    req("Cambiar el precio (PriceChanged)", "PUT", f"{G}/api/catalog/products/{{{{productId}}}}/price", {"price": 150.5}, pruebas=OK2),
    req("Ajustar el stock +5 (StockChanged)", "PUT", f"{G}/api/catalog/products/{{{{productId}}}}/stock", {"delta": 5, "reason": "Inventario"},
        pruebas=OK2),
    req("Ajustar el stock −5", "PUT", f"{G}/api/catalog/products/{{{{productId}}}}/stock", {"delta": -5, "reason": "Corrección"}, pruebas=OK2),
    req("Leer el producto", "GET", f"{G}/api/catalog/products/{{{{productId}}}}",
        pruebas=codigo(200) + '\npm.test("stock 10", () => pm.expect(pm.response.json().stock).to.eql(10));'),
    req("Esperar a que el producto llegue a la copia de Sales", "GET", f"{SAL}/api/sales/copies/products/{{{{productId}}}}",
        pruebas=reintentar("pm.response.code === 200 && Number(pm.response.json().price) === 150.5",
                           "ProductCreated y PriceChanged llegaron a la copia local de Sales"),
        descripcion="Directo a Sales: las copias locales nunca se exponen en el gateway."),
]

reservas = [  # la reserva es interna: solo la llama Sales, nunca está en un gateway
    req("Crear un producto con 2 unidades para reservar", "POST", f"{CAT}/api/catalog/products",
        {"productCode": "RS-{{unico}}", "name": "Reserva {{unico}}", "categoryId": 1, "price": 10, "stock": 2},
        antes=UNICO + '\nconst r = 900000000 + Math.floor(Math.random() * 99999999); pm.collectionVariables.set("reservaOrderId", r); pm.collectionVariables.set("reservaOrderId2", r + 1);',
        pruebas=codigo(201) + "\n" + guardar("reservaProductId", "pm.response.json().productId")),
    req("Reservar 2 unidades (201)", "POST", f"{CAT}/api/catalog/reservations",
        {"orderId": "{{n:reservaOrderId}}", "lines": [{"productId": "{{n:reservaProductId}}", "quantity": 2}]}, pruebas=codigo(201)),
    req("Reservar otra vez el mismo pedido (200, idempotente)", "POST", f"{CAT}/api/catalog/reservations",
        {"orderId": "{{n:reservaOrderId}}", "lines": [{"productId": "{{n:reservaProductId}}", "quantity": 2}]}, pruebas=codigo(200)),
    req("Otro pedido sin stock (409)", "POST", f"{CAT}/api/catalog/reservations",
        {"orderId": "{{n:reservaOrderId2}}", "lines": [{"productId": "{{n:reservaProductId}}", "quantity": 1}]}, pruebas=codigo(409)),
    req("Liberar la reserva (204)", "DELETE", f"{CAT}/api/catalog/reservations/{{{{reservaOrderId}}}}", pruebas=codigo(204)),
    req("Liberar devuelve el stock", "GET", f"{CAT}/api/catalog/products/{{{{reservaProductId}}}}",
        pruebas='pm.test("stock otra vez 2", () => pm.expect(pm.response.json().stock).to.eql(2));'),
    req("Retirar el producto", "POST", f"{CAT}/api/catalog/products/{{{{reservaProductId}}}}/retire", pruebas=OK2),
    req("La reserva NO está en el gateway público (404)", "POST", f"{G}/api/catalog/reservations", {}, pruebas=codigo(404)),
    req("La reserva NO está en el gateway privado (404)", "POST", f"{PRIV}/api/catalog/reservations", {}, cabeceras=[KEY], pruebas=codigo(404)),
]

organizacion = [
    req("Leer los países", "GET", f"{G}/api/organization/countries", pruebas=codigo(200)),
    req("Leer las sucursales", "GET", f"{G}/api/organization/branches",
        pruebas=codigo(200) + '\npm.test("al menos 20", () => pm.expect(pm.response.json().length).to.be.at.least(20));'),
    req("Leer los empleados", "GET", f"{G}/api/organization/employees", pruebas=codigo(200)),
    req("Leer los tipos de cliente", "GET", f"{G}/api/customers/customer-types", pruebas=codigo(200)),
    req("Leer un cliente de SQLDeep", "GET", f"{G}/api/customers/customers/1", pruebas=codigo(200)),
    req("Crear un país (CountryCreated)", "POST", f"{G}/api/organization/countries",
        {"countryCode": "{{countryCode}}", "name": "Postman {{unico}}", "continent": "América"},
        antes=UNICO + '\nconst L = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"; pm.collectionVariables.set("countryCode", L[Math.floor(Math.random()*26)] + L[Math.floor(Math.random()*26)]);',
        pruebas="""
const n = Number(pm.collectionVariables.get("intentos") || 0);
if (pm.response.code === 409 && n < 10) {   // el código de 2 letras ya existe: se prueba otro
  pm.collectionVariables.set("intentos", n + 1);
  pm.execution.setNextRequest(pm.info.requestName);
} else {
  pm.collectionVariables.set("intentos", 0);
  pm.test("201", () => pm.response.to.have.status(201));
  pm.collectionVariables.set("countryId", pm.response.json().countryId);
}""", descripcion="Código ISO de 2 letras mayúsculas y único: si ya existe (409), se reintenta con otro."),
    req("Código de país inválido (400)", "POST", f"{G}/api/organization/countries", {"countryCode": "xx1", "name": "Mal", "continent": "América"},
        pruebas=codigo(400)),
    req("Editar el país", "PUT", f"{G}/api/organization/countries/{{{{countryId}}}}",
        {"countryCode": "{{countryCode}}", "name": "Postman {{unico}} (editado)", "continent": "América"}, pruebas=OK2),
    req("Registrar un cliente en el país nuevo (espera la copia en Customers)", "POST", f"{G}/api/customers/customers",
        {"firstName": "Postman", "lastName": "Cliente", "email": "postman.{{unico}}@musa.test", "phone": "000",
         "countryId": "{{n:countryId}}", "city": "Lima", "customerTypeId": 1, "isActive": True},
        pruebas=reintentar("pm.response.code === 201", "CountryCreated llegó a la copia de Customers y el cliente se registró",
                           despues='if (pm.response.code === 201) pm.collectionVariables.set("customerId", pm.response.json().customerId);'),
        descripcion="Customers valida el país contra su copia local: mientras el evento no llega, responde 400 y se reintenta."),
    req("Email de cliente repetido (409)", "POST", f"{G}/api/customers/customers",
        {"firstName": "Otro", "lastName": "Cliente", "email": "postman.{{unico}}@musa.test", "countryId": 1, "city": "Lima", "customerTypeId": 1},
        pruebas=codigo(409)),
    req("Cliente en un país que Organization no conoce (400)", "POST", f"{G}/api/customers/customers",
        {"firstName": "A", "lastName": "B", "email": "sinpais.{{unico}}@musa.test", "countryId": 99999, "city": "X", "customerTypeId": 1},
        pruebas=codigo(400)),
    req("Editar el cliente (CustomerUpdated)", "PUT", f"{G}/api/customers/customers/{{{{customerId}}}}",
        {"firstName": "Postman", "lastName": "Cliente (editado)", "email": "postman.{{unico}}@musa.test", "phone": "111",
         "countryId": "{{n:countryId}}", "city": "Lima", "customerTypeId": 1, "isActive": True}, pruebas=OK2),
    req("Leer el cliente", "GET", f"{G}/api/customers/customers/{{{{customerId}}}}",
        pruebas=codigo(200) + '\npm.test("apellido editado", () => pm.expect(pm.response.json().lastName).to.eql("Cliente (editado)"));'),
    req("Abrir una sucursal en el país nuevo (BranchOpened)", "POST", f"{G}/api/organization/branches",
        {"name": "Sucursal Postman {{unico}}", "city": "Lima", "countryId": "{{n:countryId}}", "address": "Av. Postman 1", "isActive": True},
        pruebas=codigo(201) + "\n" + guardar("branchId", "pm.response.json().branchId")),
    req("Sucursal en un país inexistente (400)", "POST", f"{G}/api/organization/branches",
        {"name": "S", "city": "C", "countryId": 99999, "address": "A"}, pruebas=codigo(400)),
    req("Editar la sucursal", "PUT", f"{G}/api/organization/branches/{{{{branchId}}}}",
        {"name": "Sucursal Postman {{unico}} (editada)", "city": "Lima", "countryId": "{{n:countryId}}", "address": "Av. Postman 2", "isActive": True},
        pruebas=OK2),
    req("Contratar un empleado en la sucursal (EmployeeHired)", "POST", f"{G}/api/organization/employees",
        {"firstName": "Postman", "lastName": "Empleado", "email": "postman.{{unico}}@musa.test", "branchId": "{{n:branchId}}",
         "hireDate": "2026-12-01", "jobTitle": "Vendedor", "isActive": True},
        pruebas=codigo(201, "201 (mismo email que el cliente: otra base, otro contexto)") + "\n" + guardar("employeeId", "pm.response.json().employeeId")),
    req("Editar el empleado", "PUT", f"{G}/api/organization/employees/{{{{employeeId}}}}",
        {"firstName": "Postman", "lastName": "Empleado", "email": "postman.{{unico}}@musa.test", "branchId": "{{n:branchId}}",
         "hireDate": "2026-12-01", "jobTitle": "Gerente", "isActive": True}, pruebas=OK2),
    req("Esperar a que el cliente llegue a la copia de Sales", "GET", f"{SAL}/api/sales/copies/customers/{{{{customerId}}}}",
        pruebas=reintentar("pm.response.code === 200", "CustomerRegistered llegó a la copia local de Sales")),
]

pedido = lambda cant, extra=None: {**{"customerId": 2, "branchId": 1, "employeeId": 1,
                                      "lines": [{"productId": "{{n:productId}}", "quantity": cant}]}, **(extra or {})}
ventas = [
    req("Pedido de mostrador por el gateway (Idempotency-Key)", "POST", f"{G}/api/sales/orders", pedido(2),
        cabeceras=[("Idempotency-Key", "{{idempotencyKey}}")], antes=CLAVE,
        pruebas=codigo(201) + """
const p = pm.response.json();
pm.test("estado Created", () => pm.expect(p.status).to.eql("Created"));
pm.test("total = 2 × 150.50 (precio de Catalog)", () => pm.expect(Number(p.total)).to.eql(301));
pm.collectionVariables.set("orderId", p.orderId);""",
        descripcion="Gateway → Sales (valida contra sus copias) → reserva síncrona en Catalog → eventos y outbox. El criterio de éxito 1."),
    req("Repetir con la misma clave: el mismo pedido (200)", "POST", f"{G}/api/sales/orders", pedido(2),
        cabeceras=[("Idempotency-Key", "{{idempotencyKey}}")],
        pruebas=codigo(200) + '\npm.test("mismo orderId", () => pm.expect(pm.response.json().orderId).to.eql(Number(pm.collectionVariables.get("orderId"))));'),
    req("El stock bajó en Catalog (10 − 2)", "GET", f"{G}/api/catalog/products/{{{{productId}}}}",
        pruebas='pm.test("stock 8", () => pm.expect(pm.response.json().stock).to.eql(8));'),
    req("Pedido en línea del cliente nuevo, con dirección y una tarjeta en las notas", "POST", f"{G}/api/sales/orders",
        {"customerId": "{{n:customerId}}", "delivery": {"street": "Av. Arte 1", "city": "Lima", "country": "Perú"},
         "lines": [{"productId": "{{n:productId}}", "quantity": 1}], "notes": "Pago con 4111 1111 1111 1111"},
        cabeceras=[("Idempotency-Key", "{{idempotencyKey}}")], antes=CLAVE,
        pruebas=codigo(201) + """
const p = pm.response.json();
pm.test("la tarjeta no se guarda", () => pm.expect(p.notes).to.not.include("4111"));
pm.test("queda la marca [tarjeta eliminada]", () => pm.expect(p.notes).to.include("[tarjeta eliminada]"));
pm.collectionVariables.set("orderEnLinea", p.orderId);"""),
    req("Pedido de mostrador con la sucursal y el empleado nuevos (espera sus copias)", "POST", f"{G}/api/sales/orders",
        {"customerId": "{{n:customerId}}", "branchId": "{{n:branchId}}", "employeeId": "{{n:employeeId}}",
         "lines": [{"productId": "{{n:productId}}", "quantity": 1}]},
        cabeceras=[("Idempotency-Key", "{{idempotencyKey}}")], antes='if (!Number(pm.collectionVariables.get("intentos") || 0)) { ' + CLAVE + ' }',
        pruebas=reintentar("pm.response.code === 201 || pm.response.code === 200",
                           "BranchOpened y EmployeeHired llegaron a las copias de Sales y el pedido se creó")),
    req("Mostrador a medias: sucursal sin empleado (400)", "POST", f"{G}/api/sales/orders",
        {"customerId": 2, "branchId": 1, "lines": [{"productId": 1, "quantity": 1}]},
        cabeceras=[("Idempotency-Key", "postman-{{$guid}}")], pruebas=codigo(400)),
    req("En línea sin dirección (400)", "POST", f"{G}/api/sales/orders", {"customerId": 2, "lines": [{"productId": 1, "quantity": 1}]},
        cabeceras=[("Idempotency-Key", "postman-{{$guid}}")], pruebas=codigo(400)),
    req("Sin Idempotency-Key (400)", "POST", f"{G}/api/sales/orders", pedido(1), pruebas=codigo(400)),
    req("Producto que Sales no conoce (404)", "POST", f"{G}/api/sales/orders",
        {"customerId": 2, "branchId": 1, "employeeId": 1, "lines": [{"productId": 999999, "quantity": 1}]},
        cabeceras=[("Idempotency-Key", "postman-{{$guid}}")], pruebas=codigo(404)),
    req("Más unidades que el stock (409)", "POST", f"{G}/api/sales/orders", pedido(1000),
        cabeceras=[("Idempotency-Key", "postman-{{$guid}}")], pruebas=codigo(409, "409: la reserva no deja vender de más")),
    req("Despachar sin pagar (409)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/dispatch", {"trackingNumber": "G-1"}, pruebas=codigo(409)),
    req("Pagar (OrderPaid)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/pay", pruebas=codigo(200)),
    req("Pagar dos veces (409)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/pay", pruebas=codigo(409)),
    req("Despachar sin número de guía (400)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/dispatch", {}, pruebas=codigo(400)),
    req("Despachar con guía (OrderDispatched)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/dispatch", {"trackingNumber": "GUIA-{{unico}}"},
        pruebas=codigo(200)),
    req("Cancelar un despachado (409)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/cancel", {"reason": "Ya no lo quiero"}, pruebas=codigo(409)),
    req("Completar (OrderCompleted)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/complete", pruebas=codigo(200)),
    req("Leer el pedido completado", "GET", f"{G}/api/sales/orders/{{{{orderId}}}}",
        pruebas=codigo(200) + """
const p = pm.response.json();
pm.test("estado Completed", () => pm.expect(p.status).to.eql("Completed"));
pm.test("con su número de guía", () => pm.expect(p.trackingNumber).to.match(/^GUIA-/));"""),
    req("Cancelar el pedido en línea (OrderCancelled)", "POST", f"{G}/api/sales/orders/{{{{orderEnLinea}}}}/cancel",
        {"reason": "El cliente cambió de idea"}, pruebas=codigo(200),
        descripcion="Catalog recibe OrderCancelled y libera la reserva: el stock vuelve."),
    req("El stock vuelve en Catalog", "GET", f"{G}/api/catalog/products/{{{{productId}}}}",
        pruebas=reintentar("pm.response.json().stock === 7",
                           "OrderCancelled devolvió la unidad: 10 − 2 (mostrador) − 1 (sucursal nueva) = 7")),
]

curso = [
    req("Products: crear (MySQL, outbox)", "POST", f"{PW}/product",
        {"details": {"name": "Curso {{unico}}", "description": "Postman"}, "stock": 7, "price": 19.95}, antes=UNICO,
        pruebas=codigo(201) + '\npm.collectionVariables.set("legacyProductId", pm.response.json().value.url.split("/").pop());'),
    req("Products: la vista de lectura en Mongo lo tiene", "GET", f"{PR}/product/{{{{legacyProductId}}}}",
        pruebas=reintentar('pm.response.code === 200 && pm.response.json().stock === 7 && String(pm.response.json().price) === "19.95"',
                           "ProductCreated llegó a la vista de lectura, con precio exacto 19.95")),
    req("Products: editar detalles (conserva stock y precio)", "PUT", f"{PW}/product/updateproductdetails/{{{{legacyProductId}}}}",
        {"name": "Curso {{unico}} (editado)", "description": "Postman"}, pruebas=codigo(200)),
    req("Products por el gateway: ruta obsoleta con Deprecation", "GET", f"{G}/product-ms/product/{{{{legacyProductId}}}}",
        pruebas='pm.test("Deprecation", () => pm.expect(pm.response.headers.get("Deprecation")).to.match(/^@\\d+/));\npm.test("Link al sucesor", () => pm.expect(pm.response.headers.get("Link")).to.include("</api/catalog/products>"));'),
    req("Orders: crear (event sourcing, sin guardar la tarjeta)", "POST", f"{ORD}/order/create",
        {"deliveryDetails": {"street": "Calle 1", "city": "Lima", "country": "Perú"},
         "paymentInformation": {"cardNumber": "4111111111111111", "expireDate": "12/28", "security": "123"},
         "products": [{"productId": "{{n:legacyProductId}}", "quantity": 1}]},
        pruebas=codigo(201) + '\npm.collectionVariables.set("legacyOrderId", pm.response.json().value.orderId);'),
    req("Orders: leer (con el nombre del producto, sin tarjeta)", "GET", f"{ORD}/order/{{{{legacyOrderId}}}}",
        pruebas=reintentar('pm.response.code === 200 && pm.response.json().value.products[0].name.endsWith("(editado)")',
                           "el pedido muestra el nombre del producto",
                           despues='pm.test("no devuelve la tarjeta", () => pm.expect(pm.response.text()).to.not.include("4111"));')),
    req("Orders: estado Created", "GET", f"{ORD}/order/getorderstatus/{{{{legacyOrderId}}}}",
        pruebas='pm.test("Created", () => pm.expect(pm.response.json().value.orderStatus).to.eql("Created"));'),
    req("Orders: marcar pagado (202)", "PUT", f"{ORD}/order/markaspaid?orderId={{{{legacyOrderId}}}}", pruebas=codigo(202)),
    req("Orders: marcar enviado (202)", "PUT", f"{ORD}/order/markasdispatched?orderId={{{{legacyOrderId}}}}", pruebas=codigo(202)),
    req("Orders: marcar entregado (202)", "PUT", f"{ORD}/order/markasdelivered?orderId={{{{legacyOrderId}}}}", pruebas=codigo(202)),
    req("Orders: estado Completed", "GET", f"{ORD}/order/getorderstatus/{{{{legacyOrderId}}}}",
        pruebas='pm.test("Completed", () => pm.expect(pm.response.json().value.orderStatus).to.eql("Completed"));'),
    req("Orders: pedido inexistente (404)", "PUT", f"{ORD}/order/markaspaid?orderId=00000000-0000-0000-0000-000000000001", pruebas=codigo(404)),
    req("Orders por el gateway: ruta obsoleta con Deprecation", "GET", f"{G}/order-ms/order/{{{{legacyOrderId}}}}",
        pruebas=codigo(200) + '\npm.test("Deprecation", () => pm.expect(pm.response.headers.get("Deprecation")).to.match(/^@\\d+/));\npm.test("Link al sucesor", () => pm.expect(pm.response.headers.get("Link")).to.include("</api/sales/orders>"));'),
    req("Suscribirse por el gateway público (publica un mensaje)", "POST", f"{G}/subscribe", {"email": "publico.{{unico}}@musa.test"},
        pruebas=codigo(200)),
    req("Suscribirse directo (202)", "POST", f"{SUB}/subscription", {"email": "directo.{{unico}}@musa.test"}, pruebas=codigo(202)),
    req("Darse de baja (202)", "DELETE", f"{SUB}/subscription", {"email": "directo.{{unico}}@musa.test"}, pruebas=codigo(202)),
    req("Enviar un email (true)", "POST", f"{EMA}/email", {"from": "a@x.com", "to": "b@x.com", "subject": "Hola", "body": "Prueba"},
        pruebas=codigo(200) + '\npm.test("true", () => pm.expect(pm.response.text()).to.eql("true"));'),
]

privado = [
    req("Sin API key (401)", "GET", f"{PRIV}/", pruebas=codigo(401)),
    req("API key falsa (401)", "GET", f"{PRIV}/", cabeceras=[("apiKey", "una-clave-falsa")], pruebas=codigo(401)),
    req("API key válida (200)", "GET", f"{PRIV}/", cabeceras=[KEY], pruebas=codigo(200)),
    req("reports/ → Orders: leer el pedido del curso", "GET", f"{PRIV}/reports/order/{{{{legacyOrderId}}}}", cabeceras=[KEY], pruebas=codigo(200)),
    req("Rate limiting: 2 por hora, después 429", "GET", f"{PRIV}/rate-limiting-test", cabeceras=[KEY],
        pruebas='pm.test("200 dentro del límite o 429 al superarlo", () => pm.expect(pm.response.code).to.be.oneOf([200, 429]));',
        descripcion="Las dos primeras llamadas de cada hora dan 200; desde la tercera, 429. Por eso la prueba acepta los dos."),
    req("Las copias locales de Sales NO están en el gateway (404)", "GET", f"{G}/api/sales/copies", pruebas=codigo(404)),
]

coleccion = {
    "info": {"name": "Musa · todos los flujos",
             "description": "Todos los flujos de Musa con pruebas en cada paso: salud, Catalog y reservas, Customers y Organization, "
                            "Sales de punta a punta por el gateway, los servicios del curso, suscripciones, emails y el gateway privado. "
                            "Requiere el sistema levantado (tools/verificacion/levantar.sh). Certificados de desarrollo: en Postman, "
                            "desactiva «SSL certificate verification»; con Newman, usa --insecure. Corre las carpetas en orden: "
                            "Sales usa el producto de Catalog y el cliente, la sucursal y el empleado de Organization. Guía: tools/postman/README.md.",
             "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"},
    "variable": [{"key": k, "value": v} for k, v in [
        ("gateway", "https://localhost:7283"), ("gatewayPrivado", "https://localhost:7022"),
        ("apiKey", "b92b0bdf-da95-42a8-a2b1-780ca461aaf3"),
        ("catalog", "https://localhost:60330"), ("customers", "https://localhost:60340"), ("sales", "https://localhost:60350"),
        ("productsWrite", "https://localhost:60320"), ("productsRead", "https://localhost:60321"), ("productsConsumer", "https://localhost:60322"),
        ("orders", "https://localhost:60220"), ("ordersConsumer", "https://localhost:7225"), ("subscriptions", "https://localhost:60420"),
        ("subscriptionsConsumer", "https://localhost:7073"), ("emails", "https://localhost:60120")]]
        + [{"key": k, "value": ""} for k in ("unico", "categoryId", "productId", "productCode", "reservaProductId", "reservaOrderId", "reservaOrderId2",
                                              "countryCode", "countryId", "customerId", "branchId", "employeeId", "idempotencyKey",
                                              "orderId", "orderEnLinea", "legacyProductId", "legacyOrderId")]
        + [{"key": "intentos", "value": "0"}],
    "item": [{"name": "0 · Salud de los 13 servicios", "item": salud},
             {"name": "1 · Catalog: categorías, productos, precio y stock", "item": catalogo},
             {"name": "2 · Catalog: reservas (internas, solo las llama Sales)", "item": reservas},
             {"name": "3 · Customers y Organization: países, clientes, sucursales y empleados", "item": organizacion},
             {"name": "4 · Sales: pedidos de punta a punta por el gateway", "item": ventas},
             {"name": "5 · Servicios del curso: Products, Orders, suscripciones y emails", "item": curso},
             {"name": "6 · Gateway privado y límites", "item": privado}],
}
open(sys.argv[1], "w").write(json.dumps(coleccion, ensure_ascii=False, indent=2) + "\n")
print("colección escrita:", sum(len(f["item"]) for f in coleccion["item"]), "peticiones en", len(coleccion["item"]), "carpetas")
