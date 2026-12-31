# Nueva intención · Musa como tienda en línea

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La demostración en la nube](17-tunel.md) · Plan FDE v8, estación 1

**Estado:** estación 1 **firmada** el 30/12/2026. Sigue la estación 2. Todavía no hay diseño ni código.

## Estación 1 · Intención

**La petición, en palabras del cliente (30/12/2026):** «Lo que necesitamos es poder ampliar Musa como plataforma a que sea una tienda online.»

**Hipótesis verificable:** una persona que no conoce Musa abre un enlace, encuentra una obra, confía en ella y la compra en menos de 5 minutos, sin preguntar nada.

| | |
|---|---|
| Para qué | Demostrar el perfil de FDE del decisor: un sistema completo, desde la necesidad hasta la compra |
| Quién decide | Cristian Sifuentes |
| Quién la usa | Una persona invitada que hace de cliente |
| Quién opera | El decisor, desde Musa Web: ve el pedido, lo marca como pagado y lo despacha |
| Dolor | Hoy Musa solo se puede enseñar desde el panel interno. Quien la ve no puede vivirla como cliente |
| Qué vende | Solo lo de Musa |

### Criterio de éxito

1. **Tres personas que no conocen Musa** completan la compra, **las tres**, en menos de 5 minutos desde que abren el enlace y sin ayuda. El decisor observa sin intervenir; donde se atoren queda anotado.
2. Cada pedido aparece en Musa Web con el stock descontado.
3. Ningún pedido confirmado se cancela por falta de stock.

### Qué no es

- No vende de verdad: el pago es simulado, y la tienda lo dice claramente.
- No es un marketplace ni tiene vendedores.
- No pide datos de tarjeta ni datos personales reales.
- No es producción: el enlace funciona mientras la demostración esté encendida.

### Riesgos que se nombran desde el primer día

| Riesgo | Dónde se resuelve |
|---|---|
| Las obras no tienen fotos, y sin fotos cuesta confiar en una obra | Estación 2 |
| El código de acceso (D35) gasta parte de los 5 minutos | Estación 2 |
| Los 39 productos de SQLDeep no se ofrecen en pedidos nuevos (D29) | Estación 4 |
| Los productos de prueba aparecerían en la tienda | Estación 4 |

### De dónde sale

Reseñas públicas de Farfetch y de tiendas de arte, leídas a través de un buscador el 30/12/2026. Son una muestra, no una medición, y los sitios de quejas atraen a los más molestos.

| Lo que se repite | Qué significa para Musa |
|---|---|
| Pedidos cancelados por falta de stock después de confirmarlos | Musa ya reserva el stock antes de confirmar (D5) |
| Atención lenta o sin respuesta | El cliente debe poder ver su pedido sin preguntar |
| Dudas sobre la autenticidad; en arte, certificados que no llegan y obras dañadas | La ficha de la obra tiene que dar confianza |
| Reembolsos que no llegan | Musa no cobra ni gestiona devoluciones: aquí queda fuera |

**Firmado por Cristian Sifuentes, 30/12/2026.** El cómo no se decide aquí: es la estación 4.
