# Análisis costo/beneficio

**ESCENARIO HIPOTÉTICO.** Esta sección no usa datos de una empresa real. Todos los parámetros son supuestos explícitos,
con una nota cada uno, en `docs/reporte/supuestos/costo_beneficio.json`, y todas las cifras las calcula
`scripts/reporte/costo_beneficio.py`<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->. Cambiar un supuesto y
volver a generar el documento actualiza las tablas y la gráfica.

## Supuestos

La empresa hipotética es una paquetería local de Monclova con 3 vehículos, 300 envíos diarios y 26 días hábiles al
mes. Los costos son el desarrollo (horas por fase y rol a tarifa de practicante), la capacitación y un mantenimiento
mensual; el equipo de cómputo, las licencias y el hospedaje cuestan cero porque se usa el equipo existente, las
herramientas son libres y la versión web corre en la red local. Los beneficios provienen de tres fuentes: menos
kilómetros por seguir rutas mínimas y recorridos planificados, menos tiempo del despachador al decidir el orden de
salida y menos reentregas por entregas fallidas. La @tbl:cb-supuestos los resume.

<!-- incluir: generado/costo_beneficio.md -->

## Resultados del escenario base

La inversión inicial es de 7,000 MXN (112 horas de desarrollo por 6,160 MXN y 840 MXN de capacitación) y el
mantenimiento cuesta 220 MXN al mes. El beneficio mensual estimado es de 4,654.87 MXN: 2,293.20 MXN por 748.8 km menos
al mes, 606.67 MXN por el tiempo del despachador y 1,755.00 MXN por 39 reentregas evitadas
(@tbl:cb-base)<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->.

Con una tasa de descuento anual de 12 % (0.9489 % mensual equivalente), el flujo de la @tbl:cb-flujo da un VPN a
12 meses de 43,076.37 MXN, una relación beneficio/costo de 5.54, un ROI de 479.4 % y una recuperación de la inversión en
1.6 meses, tanto simple como descontada<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->.

## Análisis de sensibilidad

Se variaron los dos supuestos más inciertos: la reducción de kilómetros atribuible a las rutas mínimas y el costo de
desarrollo (@tbl:cb-sensibilidad y @fig:costo-beneficio). Incluso el escenario pesimista, con solo 3 % menos de
kilómetros y el doble de costo de desarrollo, conserva un VPN positivo de 20,732.80 MXN y recupera la inversión en 4.4
meses<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->.

![Flujo acumulado descontado a 12 meses en los tres escenarios del caso hipotético.](img/generadas/costo_beneficio.png){#fig:costo-beneficio width=15cm}

## Interpretación

El resultado base es viable, pero conviene leerlo con cautela por dos razones. Primera: el costo de desarrollo es bajo
porque se valora a tarifa de practicante; el VPN base llega a cero cuando ese costo se multiplica por 7.99, es decir,
alrededor de 49,236 MXN<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->, de modo que un desarrollo contratado a
precio comercial podría no recuperarse en un año. Segunda: los beneficios dependen de porcentajes supuestos (reducción
de kilómetros y de entregas fallidas) que solo una prueba piloto con datos reales podría confirmar. Ninguno de los
supuestos se ajustó para forzar el resultado.
