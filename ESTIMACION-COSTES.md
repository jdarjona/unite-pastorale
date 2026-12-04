# Estimación de costes: base de datos activa, dominio y HTTPS

**Fecha de consulta:** 4 de diciembre de 2026  
**Moneda:** Neon, Render y Vercel publican estos importes en USD; el IVA puede añadirse según la dirección de facturación. El precio del dominio indicado abajo ya incluye IVA.

## Resumen

Para mantener el compute de Neon activo todo el mes, el cálculo mínimo de referencia es **unos 19,35 USD/mes**, más el almacenamiento utilizado. Un dominio belga `.be` cuesta **8,39 EUR el primer año** y **9,47 EUR/año al renovar** con el precio consultado en OVHcloud.

El certificado TLS/SSL no debería añadir coste: Vercel y Render emiten y renuevan certificados administrados para los dominios personalizados.

## Cálculo de Neon

El plan Free suspende el compute después de cinco minutos y no permite desactivar la suspensión. En el plan Launch sí se puede mantener activo continuamente.

Tomando el compute mínimo de referencia de **0,25 CU** y un mes medio de **730 horas**:

```text
0,25 CU × 730 horas × 0,106 USD/CU-hora = 19,345 USD/mes
```

**Estimación redondeada: 19,35 USD/mes solo por compute.** El uso continuo equivale a unos 182,5 CU-horas al mes, por encima de las 100 CU-horas mensuales incluidas en Free.

Se añaden, si corresponden:

- PostgreSQL: **0,35 USD por GB-mes**.
- Neon Object Storage: **0,023 USD por GB-mes**.
- Transferencia pública: Launch incluye 500 GB por proyecto/mes; después, **0,09 USD por GB**.
- Snapshots y restauración instantánea pueden tener cargos adicionales según el volumen y la configuración.

El importe real depende del tamaño almacenado y del compute que requiera la carga. Si se configura más de 0,25 CU como mínimo, el coste continuo aumenta proporcionalmente. El plan Launch no incluye SLA de disponibilidad; si se necesita un SLA contractual, Neon Scale publica un precio de compute de 0,222 USD/CU-hora y sí incluye SLA. A 0,25 CU permanentemente activo serían unos **40,52 USD/mes de compute**, además del almacenamiento y otros consumos.

> «Compute siempre activo» evita la suspensión por inactividad, pero no significa que nunca haya mantenimiento o interrupciones. No equivale a una garantía de disponibilidad.

## Dominio y certificados

| Concepto | Coste de referencia |
|---|---:|
| Dominio `.be`, primer año | 6,99 EUR sin IVA / **8,39 EUR con IVA** |
| Renovación anual `.be` | 7,89 EUR sin IVA / **9,47 EUR con IVA** |
| TLS/SSL automático en Vercel | **0 USD** adicional |
| TLS/SSL automático en Render | **0 USD** adicional |

El sitio puede usar el dominio principal o `www`, y la API un subdominio como `api.ejemplo.be`. Hay que añadir cada nombre en el alojamiento correspondiente y configurar sus registros DNS. Vercel y Render se ocupan de emitir y renovar sus certificados.

## Escenarios mensuales

Los totales de esta tabla son aproximados, en USD y antes de impuestos. El dominio se cobra por año en EUR y se muestra por separado.

| Escenario | Servicios mensuales | Dominio |
|---|---:|---:|
| Solo API de Render en Starter; Neon permanece en Free y puede suspenderse | **7 USD/mes** mientras Neon se mantenga dentro de los límites gratuitos | 8,39 EUR el primer año; después 9,47 EUR/año |
| Neon siempre activo; mantener el alojamiento actual | **19,35 USD/mes + almacenamiento** | 8,39 EUR el primer año; después 9,47 EUR/año |
| Neon activo y API de Render sin suspensión | **26,35 USD/mes + almacenamiento** | 8,39 EUR el primer año; después 9,47 EUR/año |
| Lo anterior y Vercel Pro, si se necesita ese plan | **46,35 USD/mes + almacenamiento** | 8,39 EUR el primer año; después 9,47 EUR/año |

Render Starter para la API está publicado a **7 USD/mes**. La API actual en Render Free puede suspenderse tras 15 minutos sin tráfico y tardar alrededor de un minuto en volver a responder.

En la primera opción, Neon sigue en Free: su compute puede suspenderse después de cinco minutos sin consultas y se reactiva cuando la API lo necesita, normalmente en unos cientos de milisegundos. La base de datos conserva sus datos. El coste de Neon puede dejar de ser cero si se superan los límites gratuitos de compute, almacenamiento u otros recursos.

Vercel Hobby cuesta 0 USD y puede mantenerse si el uso y los límites del proyecto encajan con ese plan. Vercel Pro parte de **20 USD/mes por asiento de desarrollador**; no lo incluyo como obligatorio. Si se permanece en Hobby, la opción con Neon activo y Render Starter cuesta **26,35 USD/mes + almacenamiento**.

## Recomendación

Para probar la mejora con el menor coste, empezaría con **Render Starter para la API (7 USD/mes) y Neon Free con suspensión automática**. Así se elimina el arranque de alrededor de un minuto de la API; puede quedar una breve reactivación de la base de datos. El HTTPS sigue incluido, sin comprar un certificado aparte.

Si más adelante se quiere evitar también la suspensión del compute de Neon, se puede cambiar a Launch y sumar unos **19,35 USD/mes** de referencia. Con Render Starter, el total sería entonces aproximadamente **26,35 USD/mes más almacenamiento**. Conviene revisar en Neon el tamaño del compute y el almacenamiento facturado, y configurar alertas de gasto.

## Fuentes oficiales consultadas

- [Neon: precios y tarifas](https://neon.com/pricing.md) — planes, coste por CU-hora y almacenamiento.
- [Neon: Scale to Zero](https://neon.com/docs/introduction/scale-to-zero.md) — qué planes permiten desactivar la suspensión.
- [Neon: configuración de Scale to Zero](https://neon.com/docs/guides/scale-to-zero-guide.md) — configuración y comportamiento de compute activo.
- [Render: precios](https://render.com/pricing) — planes de servicio y coste de compute.
- [Render: plan gratuito](https://render.com/docs/free) — suspensión de servicios web tras 15 minutos y tiempo de reactivación.
- [Render: TLS administrado](https://render.com/docs/tls) — certificados TLS gratuitos y renovación automática.
- [Vercel: precios](https://vercel.com/pricing) — Hobby, Pro y certificados incluidos.
- [Vercel: dominios](https://vercel.com/docs/domains/working-with-domains) — uso y configuración de dominios.
- [OVHcloud: dominio `.be`](https://www.ovhcloud.com/fr/domains/tld/be/) — alta y renovación, IVA incluido.
