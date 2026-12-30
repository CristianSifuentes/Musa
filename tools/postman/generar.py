# Genera Musa.postman_collection.json: python3 tools/postman/generar.py tools/postman/Musa.postman_collection.json
import json, sys

def req(nombre, metodo, url, cuerpo=None, cabeceras=(), pruebas="", antes="", descripcion=""):
    r = {"name": nombre, "request": {"method": metodo, "header": [{"key": k, "value": v} for k, v in cabeceras],
                                    "url": url, "description": descripcion}}
    if cuerpo is not None:
        r["request"]["header"].append({"key": "Content-Type", "value": "application/json"})
        r["request"]["body"] = {"mode": "raw", "raw": json.dumps(cuerpo, ensure_ascii=False, indent=2), "options": {"raw": {"language": "json"}}}
    ev = []
    if antes: ev.append({"listen": "prerequest", "script": {"type": "text/javascript", "exec": antes.strip().splitlines()}})
    if pruebas: ev.append({"listen": "test", "script": {"type": "text/javascript", "exec": pruebas.strip().splitlines()}})
    if ev: r["event"] = ev
    return r

def reintentar(condicion, mensaje, maximo=20):
    """Repite la misma petición cada segundo hasta que se cumpla la condición (lo asíncrono tarda un poco)."""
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
}}"""

G, S = "{{gateway}}", "{{sales}}"
pedido = lambda cantidad: {"customerId": 2, "branchId": 1, "employeeId": 1,
                           "lines": [{"productId": "{{productId}}", "quantity": cantidad}]}
def cuerpo_pedido(cantidad):  # productId sin comillas en el JSON
    return pedido(cantidad)

flujo = [
    req("1. Crear un producto en Catalog", "POST", f"{G}/api/catalog/products",
        {"productCode": "PM-{{$timestamp}}", "name": "Postman {{$timestamp}}", "categoryId": 1, "price": 150.5, "stock": 10},
        pruebas="""
pm.test("201 Created", () => pm.response.to.have.status(201));
pm.collectionVariables.set("productId", pm.response.json().productId);""",
        descripcion="Catalog guarda el producto y publica ProductCreated por su outbox."),
    req("2. Esperar a que el producto llegue a la copia de Sales", "GET", f"{S}/api/sales/copies/products/{{{{productId}}}}",
        pruebas=reintentar("pm.response.code === 200", "el producto llegó a la copia local de Sales (evento ProductCreated)"),
        descripcion="Directo a Sales (:60350): las copias locales nunca se exponen en el gateway. Sales valida los pedidos contra su copia, así que hay que esperar el evento."),
    req("3. Crear el pedido por el gateway (Idempotency-Key)", "POST", f"{G}/api/sales/orders", cuerpo_pedido(2),
        cabeceras=[("Idempotency-Key", "{{idempotencyKey}}")],
        antes='pm.collectionVariables.set("idempotencyKey", "postman-" + pm.variables.replaceIn("{{$guid}}"));',
        pruebas="""
pm.test("201 Created", () => pm.response.to.have.status(201));
const p = pm.response.json();
pm.test("estado Created", () => pm.expect(p.status).to.eql("Created"));
pm.test("total = 2 × 150.50 (precio de Catalog)", () => pm.expect(Number(p.total)).to.eql(301));
pm.collectionVariables.set("orderId", p.orderId);""",
        descripcion="Gateway → Sales → reserva síncrona en Catalog → outbox. El criterio de éxito 1, de punta a punta."),
    req("4. Repetir el mismo pedido con la misma clave", "POST", f"{G}/api/sales/orders", cuerpo_pedido(2),
        cabeceras=[("Idempotency-Key", "{{idempotencyKey}}")],
        pruebas="""
pm.test("200: devuelve el pedido existente, no crea otro", () => pm.response.to.have.status(200));
pm.test("mismo orderId", () => pm.expect(pm.response.json().orderId).to.eql(Number(pm.collectionVariables.get("orderId"))));""",
        descripcion="Un reintento del cliente con la misma clave nunca vende dos veces."),
    req("5. El stock bajó en Catalog", "GET", f"{G}/api/catalog/products/{{{{productId}}}}",
        pruebas="""pm.test("stock 10 − 2 = 8", () => pm.expect(pm.response.json().stock).to.eql(8));"""),
    req("6. Pagar", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/pay", pruebas='pm.test("200", () => pm.response.to.have.status(200));'),
    req("7. Despachar sin número de guía (regla: 400)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/dispatch", {},
        pruebas='pm.test("400: la guía es obligatoria", () => pm.response.to.have.status(400));'),
    req("8. Despachar con número de guía", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/dispatch", {"trackingNumber": "GUIA-{{$timestamp}}"},
        pruebas='pm.test("200", () => pm.response.to.have.status(200));'),
    req("9. Completar", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/complete", pruebas='pm.test("200", () => pm.response.to.have.status(200));'),
    req("10. Cancelar un pedido completado (regla: 409)", "POST", f"{G}/api/sales/orders/{{{{orderId}}}}/cancel", {"reason": "Ya no lo quiero"},
        pruebas='pm.test("409: solo se cancela desde Created o Paid", () => pm.response.to.have.status(409));'),
    req("11. Leer el pedido completado", "GET", f"{G}/api/sales/orders/{{{{orderId}}}}",
        pruebas="""
const p = pm.response.json();
pm.test("estado Completed", () => pm.expect(p.status).to.eql("Completed"));
pm.test("con su número de guía", () => pm.expect(p.trackingNumber).to.match(/^GUIA-/));"""),
]

cancelar = [
    req("1. Crear otro pedido", "POST", f"{G}/api/sales/orders", cuerpo_pedido(1),
        cabeceras=[("Idempotency-Key", "{{idempotencyKey}}")],
        antes='pm.collectionVariables.set("idempotencyKey", "postman-" + pm.variables.replaceIn("{{$guid}}"));',
        pruebas="""
pm.test("201 Created", () => pm.response.to.have.status(201));
pm.collectionVariables.set("orderId2", pm.response.json().orderId);"""),
    req("2. Cancelar", "POST", f"{G}/api/sales/orders/{{{{orderId2}}}}/cancel", {"reason": "El cliente cambió de idea"},
        pruebas='pm.test("200", () => pm.response.to.have.status(200));',
        descripcion="Sales publica OrderCancelled; Catalog libera la reserva al recibirlo."),
    req("3. El stock vuelve en Catalog", "GET", f"{G}/api/catalog/products/{{{{productId}}}}",
        pruebas=reintentar("pm.response.json().stock === 8", "OrderCancelled devolvió la unidad: stock otra vez en 8")),
]

reglas = [
    req("Pedido sin Idempotency-Key (400)", "POST", f"{G}/api/sales/orders", cuerpo_pedido(1),
        pruebas='pm.test("400", () => pm.response.to.have.status(400));'),
    req("Producto que Sales no conoce (404)", "POST", f"{G}/api/sales/orders",
        {"customerId": 2, "branchId": 1, "employeeId": 1, "lines": [{"productId": 999999, "quantity": 1}]},
        cabeceras=[("Idempotency-Key", "postman-{{$guid}}")], pruebas='pm.test("404", () => pm.response.to.have.status(404));'),
    req("La reserva de stock NO está en el gateway (404)", "POST", f"{G}/api/catalog/reservations", {},
        pruebas='pm.test("404: la reserva solo la llama Sales", () => pm.response.to.have.status(404));'),
    req("Ruta vieja: avisa su obsolescencia", "GET", f"{G}/order-ms/order/00000000-0000-0000-0000-000000000001",
        pruebas="""
pm.test("cabecera Deprecation", () => pm.expect(pm.response.headers.get("Deprecation")).to.match(/^@\\d+/));
pm.test("Link al sucesor", () => pm.expect(pm.response.headers.get("Link")).to.include('</api/sales/orders>; rel="successor-version"'));"""),
    req("Clientes y organización por el gateway", "GET", f"{G}/api/organization/countries",
        pruebas='pm.test("200", () => pm.response.to.have.status(200));'),
]

coleccion = {
    "info": {"name": "Musa · flujos por el gateway",
             "description": "Pedido de punta a punta por el gateway público de Musa, con pruebas en cada paso. Requiere el sistema levantado "
                            "(tools/verificacion/levantar.sh). Los certificados son de desarrollo: en Postman, desactiva «SSL certificate "
                            "verification»; con Newman, usa --insecure. Detalle en tools/postman/README.md.",
             "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"},
    "variable": [{"key": "gateway", "value": "https://localhost:7283"}, {"key": "sales", "value": "https://localhost:60350"},
                 {"key": "productId", "value": ""}, {"key": "orderId", "value": ""}, {"key": "orderId2", "value": ""},
                 {"key": "idempotencyKey", "value": ""}, {"key": "intentos", "value": "0"}],
    "item": [{"name": "1 · Pedido de punta a punta", "item": flujo},
             {"name": "2 · Cancelar devuelve el stock", "item": cancelar},
             {"name": "3 · Reglas y límites", "item": reglas}],
}
texto = json.dumps(coleccion, ensure_ascii=False, indent=2)
texto = texto.replace('"productId": "{{productId}}"', '"productId": {{productId}}')  # número, no texto
texto = texto.replace('\\"productId\\": \\"{{productId}}\\"', '\\"productId\\": {{productId}}')
open(sys.argv[1], "w").write(texto + "\n")
print("colección escrita:", sum(len(f["item"]) for f in coleccion["item"]), "peticiones")
