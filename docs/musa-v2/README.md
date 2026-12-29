# Scattered v2 · el dominio Musa sobre la plataforma distribuida

Scattered evoluciona **en su lugar** (rama `features/musa-v2`, nacida de `features/integration-flow`) para dejar el dominio de ejemplo (Products, Orders) y adoptar el dominio real de [SQLDeep](https://github.com/CristianSifuentes/SQLDeep): las 9 tablas de Musa, una tienda online de arte en 12 países. Solo se usan dos fuentes: **SQLDeep** (dominio, datos, scripts y los 100 ejercicios) y **Scattered** (la plataforma distribuida). El objetivo es un sistema evolutivo y no disruptivo, que pueda crecer en la nube sin atarse a un proveedor.

El trabajo sigue el *Plan estratégico FDE v2*: diez estaciones, cada una con su entregable y su puerta. No se pasa a la siguiente sin cruzar la puerta.

| Estación | Entregable | Estado |
|---|---|---|
| 1 · Intención | [Ficha de oportunidad](01-intencion.md) | **Firmada** el 28/12/2026 |
| 2 · Descubrimiento | [Bitácora, glosario y alcance](02-descubrimiento.md) | **Confirmada** el 28/12/2026 |
| 3 · Auditoría | [Tabla de auditoría](03-auditoria.md) | Cerrada |
| 4 · Tamaño justo y decisiones | [Registro de decisiones y riesgos](04-decisiones.md) | **Aprobada** el 28/12/2026 (D1–D16) |
| 6 · Arquitectura | [`ARCHITECTURE.md`](../../ARCHITECTURE.md) en la raíz | v0 |
| 7 · Construir, paso 1 · Plataforma | 1.1 [Línea base de no disrupción](../../tools/verificacion/README.md): 35/35 · 1.2–1.7 .NET 10 LTS, versiones fijas, perfiles de compose | 1.1 hecho |
| 8–11 | Blindar, desplegar y medir | Pendiente |

Reglas que gobiernan todo el recorrido:
- **Diagnostica antes de recetar.**
- **Lo que no está escrito está fuera de alcance.**
- **Una decisión que no está escrita no existe.**
- **Un monolito que funciona vale más que microservicios que se caen.**
