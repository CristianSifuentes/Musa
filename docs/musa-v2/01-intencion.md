# Estación 1 · Intención: ficha de oportunidad

[← Scattered v2](README.md)

La petición llegó disfrazada de solución («crear una versión distribuida con las 9 tablas»). Aquí se convierte en una hipótesis verificable: qué duele, cuánto cuesta y quién decide.

## La petición, en palabras del cliente
> Que no exista «Scattered es distribuido pero con un dominio de juguete (Products y Orders)». Usar las 9 tablas de SQLDeep, tomar lo mejor de SQLDeep y de Scattered, y tener algo evolutivo y no disruptivo que pueda crecer en la nube.

## MEDDIC
| | |
|---|---|
| **Métrica** | Ver «Criterio de éxito», abajo |
| **Comprador económico** | Cristian Sifuentes: decide el alcance y el tiempo que se invierte |
| **Criterios de decisión** | Se acepta cuando: el dominio de las 9 tablas corre entre servicios reales; ningún flujo que hoy funciona se rompe al migrar; todo se puede reconstruir desde cero en una máquina limpia y desplegar en la nube |
| **Proceso de decisión** | Una persona: revisa los cambios en VS Code antes de cada commit y aprueba cada puerta de estación |
| **Dolor identificado** | 1) El dominio de Scattered (Products, Orders) no tiene las reglas, los datos ni las preguntas de negocio de un sistema real. 2) El dominio real de SQLDeep vive en una sola base, sin servicios. 3) Scattered no está listo para la nube: sin imágenes, en .NET 8 (fuera de soporte), con dependencias sin versión fija y sin outbox |
| **Campeón** | El mismo decisor. Quien opera el sistema también |

## Contexto (hoja K.1)
| | |
|---|---|
| Tipo de organización | Laboratorio personal de aprendizaje y portafolio: una persona que actúa como cliente, arquitecto y equipo |
| Postura ante el riesgo | Busca el riesgo técnico para aprender, pero **no acepta romper lo que ya funciona** («evolutivo y no disruptivo») |
| Estrategia | Exploración: aprender a construir y operar un sistema distribuido con un dominio real, pensando en la nube |
| Metodología | Ramas `features/*` → `develop` → `main`, commits atómicos y revisión en VS Code antes de cada commit |
| Cómo se comunica el equipo | Una persona. Por la ley de Conway, los límites de los servicios no pueden responder a equipos; responden a los **contextos del dominio** |
| Restricción dura | Mac de 8 GB con Docker Desktop a 4 GB. El stack completo de Scattered ya agotó esa memoria dos veces |

## Riesgo que se nombra desde el día 1
Tu plan advierte contra el **desarrollo orientado al currículum**: elegir tecnología por lo que suma a la hoja de vida. Aquí distribuir **es** parte del objetivo (aprender a operar un sistema distribuido), y queda escrito como una decisión consciente. La consecuencia práctica es que cada servicio nuevo tiene que justificar su frontera con el dominio (estación 4), no con la moda.

## Criterio de éxito (firmado)
La v1 está terminada cuando se cumplen las cinco condiciones:
1. **Un pedido se crea de punta a punta entre al menos 4 servicios** (gateway, Ventas, Catálogo, y Clientes u Organización), con el modelo de las 9 tablas.
2. **Ningún pedido se pierde ni se vende dos veces** aunque se apague RabbitMQ o cualquier servicio durante la operación (pruebas de caos).
3. **Los 89 ejercicios de lectura de SQLDeep** (1–69, 79–94 y 96–100) dan el mismo resultado contra la base de reportes del sistema distribuido que contra la base original. Los 11 que escriben (70–78, 95 y 99: transacciones, triggers, `MERGE`, reservas) no aplican a una base de solo lectura; su intención la cubren las condiciones 1 y 2.
4. **Ningún flujo documentado de `integration-flow` se rompe** mientras convive con el dominio nuevo; las rutas viejas avisan su obsolescencia antes de retirarse.
5. **El perfil `nucleo` de Docker cabe en 3 GB**, y el sistema se reconstruye desde cero con un comando.

## Puerta de salida
- [x] Se puede nombrar a quien decide y a quien opera.
- [x] El decisor aceptó el criterio de éxito, con un ajuste en la condición 3 (los 89 ejercicios de lectura, no los 100).

**Firmado por Cristian Sifuentes, 28/12/2026.**
