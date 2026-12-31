# La prueba con tres personas (O1)

[← Musa como tienda](18-tienda.md) · Fase 6

**Pregunta:** ¿alguien que no conoce Musa compra una obra en menos de 5 minutos y sin ayuda? **Pasa** si lo logran las tres.

**Estado:** pendiente. Nadie la ha hecho todavía.

## Antes

- [ ] Tres personas que no conozcan Musa ni hayan oído cómo funciona, de una en una y con computadora.
- [ ] La demostración encendida (`tools/nube/demo.sh publicar`) y una compra propia hecha y cancelada ese mismo día.
- [ ] A mano: el enlace, el **código de comprador** (nunca el de operador) y un cronómetro.

## Qué decirles

Leer esto tal cual, y nada más:

> «Te voy a dar un enlace y un código. Es una tienda de demostración: no se cobra ni se envía nada. Entra, elige una obra que te guste y cómprala. **Usa datos inventados**, no los tuyos. Si puedes, di en voz alta lo que piensas. Yo no voy a poder ayudarte.»

**Falta decidir** si se añade esta frase: «Primero verás un aviso de GitHub en inglés; pulsa *Continue*». Ese aviso lo pone GitHub antes de la tienda, dice que solo se continúe si se confía en quien envió el enlace, y no se puede quitar. Se propone decirla, porque no es parte de lo que se prueba, y mantener el cronómetro desde que abre el enlace.

El cronómetro empieza cuando abre el enlace y termina cuando ve «Gracias, tu pedido está hecho».

## Mientras compra

- **No ayudar.** Si pregunta, contestar: «¿Tú qué harías?». Si hay que ayudar para que siga, esa persona cuenta como no lograda, aunque termine.
- Anotar dónde duda, qué lee dos veces y qué pulsa por error, con el minuto.

## Al terminar, tres preguntas

1. ¿Qué fue lo más confuso?
2. ¿Confiarías en esta tienda para comprar una obra de verdad? ¿Por qué?
3. ¿Qué te faltó?

## Resultados

Sin nombres ni datos personales: este documento es público.

| Persona | Compró sin ayuda | Tiempo | Dónde dudó | Qué dijo |
|---|---|---|---|---|
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |

**Veredicto:** pendiente.

**Si no pasa,** no se cambia el umbral. Se anota qué falló, se corrige lo que más se repita y se prueba con tres personas **nuevas**: quien ya compró una vez ya sabe hacerlo.

## Después

Cancelar los pedidos en Musa Web, para que las piezas vuelvan a estar disponibles, y apagar la máquina: `tools/nube/demo.sh apagar`.
