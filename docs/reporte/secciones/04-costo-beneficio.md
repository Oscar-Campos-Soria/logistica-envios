# Análisis costo/beneficio

**ESCENARIO HIPOTÉTICO.** Esta sección no usa datos de una empresa real. Todos los parámetros son supuestos explícitos,
con su justificación, en `docs/reporte/supuestos/costo_beneficio.json`, y todas las cifras las calcula
`scripts/reporte/costo_beneficio.py`<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->. Cambiar un supuesto y
volver a generar el documento actualiza las tablas y las gráficas. Los indicadores siguen las definiciones usuales de
la ingeniería económica (Blank y Tarquin, 2012): valor presente neto (VPN), tasa interna de retorno (TIR), relación
beneficio/costo (B/C), retorno sobre la inversión (ROI) y periodo de recuperación.

## Supuestos

La empresa hipotética es una paquetería local de Monclova con 3 vehículos, 300 envíos diarios y 26 días hábiles al
mes. Los costos son el desarrollo (horas por fase y rol a tarifa de practicante), la capacitación y un mantenimiento
mensual; el equipo de cómputo, las licencias y el hospedaje cuestan cero porque se usa el equipo existente, las
herramientas son libres y la versión web corre en la red local. Los beneficios provienen de tres fuentes: menos
kilómetros por seguir rutas mínimas y recorridos planificados, menos tiempo del despachador al decidir el orden de
salida y menos reentregas por entregas fallidas. La @tbl:cb-supuestos presenta cada supuesto con su justificación.

<!-- incluir: generado/costo_beneficio.md -->

## Resultados del escenario base

La inversión inicial es de 7,000 MXN (112 horas de desarrollo por 6,160 MXN, desglosadas por fase en la
@fig:presupuesto-fases de la sección 6, y 840 MXN de capacitación) y el
mantenimiento cuesta 220 MXN al mes. El beneficio mensual estimado es de 4,654.87 MXN: 2,293.20 MXN por 748.8 km menos
al mes, 606.67 MXN por el tiempo del despachador y 1,755.00 MXN por 39 reentregas evitadas
(@tbl:cb-base)<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->.

Con una tasa de descuento anual de 12 % (0.9489 % mensual equivalente), el flujo de la @tbl:cb-flujo da un VPN a
12 meses de 43,076.37 MXN, una TIR de 63.2 % mensual, una relación beneficio/costo de 5.54, un ROI de 479.4 % y una
recuperación de la inversión en 1.6 meses, tanto simple como descontada<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->.
La TIR mensual es mucho mayor que la tasa de descuento mensual (0.9489 %), lo que confirma el VPN positivo; su
equivalente anual no se interpreta porque una inversión tan pequeña frente al beneficio mensual produce cifras sin
sentido práctico.

## Flujo de caja y punto de recuperación

La @fig:costo-beneficio muestra el flujo acumulado descontado de los tres escenarios. El rombo marca el mes, interpolado,
en que cada curva cruza el cero, es decir, el punto de recuperación de la inversión.

![Flujo acumulado descontado a 12 meses en los tres escenarios del caso hipotético.](img/generadas/costo_beneficio.png){#fig:costo-beneficio nota="Los rombos marcan el punto de recuperación descontado de cada escenario. Fuente: docs/reporte/fuentes/costo_beneficio.txt; elaboración propia con scripts/reporte/costo_beneficio.py."}

Las tres curvas empiezan en negativo (la inversión del mes 0) y crecen de forma casi lineal porque el beneficio y el
mantenimiento mensuales son constantes. El escenario optimista se recupera en 1.0 meses, el base en 1.6 y el pesimista
en 4.5 meses descontados<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->: aun con el doble de costo de
desarrollo y solo 3 % menos de kilómetros, la inversión se recupera dentro del primer semestre.

## Análisis de sensibilidad

Se variaron los dos supuestos más inciertos en tres escenarios: la reducción de kilómetros atribuible a las rutas
mínimas y el costo de desarrollo (@tbl:cb-sensibilidad). Incluso el escenario pesimista conserva un VPN positivo de
20,732.80 MXN<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->.

Para ver qué supuesto pesa más, la @fig:tornado-vpn mueve cada uno, por separado, al 80 % y al 120 % de su valor base y
recalcula el VPN.

![Sensibilidad del VPN base a una variación de ±20 % en cada supuesto.](img/generadas/tornado_vpn.png){#fig:tornado-vpn nota="Cada barra va del VPN con el supuesto al 80 % al VPN con el supuesto al 120 %; la línea negra es el VPN base. Fuente: docs/reporte/fuentes/costo_beneficio.txt; elaboración propia."}

Los supuestos del ahorro por ruteo (rendimiento del vehículo, precio del litro, kilómetros diarios, número de vehículos
y reducción de kilómetros) son los de mayor efecto: mueven el VPN entre unos 37,900 y 49,500
MXN<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->. Los de las reentregas les siguen, y la tasa de descuento
es el de menor efecto. En ningún caso el VPN se acerca a cero, de modo que la conclusión no depende de un solo supuesto;
varios supuestos producen barras idénticas porque entran al beneficio como factores de un mismo producto.

## Interpretación

El resultado base es viable, pero conviene leerlo con cautela por dos razones. Primera: el costo de desarrollo es bajo
porque se valora a tarifa de practicante; el VPN base llega a cero cuando ese costo se multiplica por 7.99, es decir,
alrededor de 49,236 MXN<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->, de modo que un desarrollo contratado a
precio comercial podría no recuperarse en un año. Segunda: los beneficios dependen de porcentajes supuestos (reducción
de kilómetros y de entregas fallidas) que solo una prueba piloto con datos reales podría confirmar. Ninguno de los
supuestos se ajustó para forzar el resultado.
