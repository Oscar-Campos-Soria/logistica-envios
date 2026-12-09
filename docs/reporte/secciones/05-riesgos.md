# Gestión de riesgos

La gestión de riesgos sigue los procesos de la guía del PMBOK (Project Management Institute, 2017): identificar,
analizar de forma cualitativa y cuantitativa, planificar la respuesta y monitorear. Esta sección presenta el plan y el
registro de los 13 riesgos reales del proyecto<!-- fuente: docs/reporte/datos/riesgos.json -->.

## Plan de gestión de riesgos

1. **Identificación.** Los riesgos se identificaron al revisar la rúbrica, la arquitectura y las decisiones técnicas
   de cada fase, y se clasifican en cuatro categorías: tecnológico, operativo, organizacional y legal. Cada riesgo se
   redacta como causa, evento y consecuencia (@tbl:riesgos).
2. **Análisis cualitativo.** La probabilidad (P) y el impacto (I) se estiman en una escala de 1 a 5 por juicio del
   equipo. El mapa de calor de la @fig:matriz-riesgos ubica cada riesgo según su valor inherente, antes de la respuesta.
3. **Análisis cuantitativo.** La exposición es P × I y clasifica el riesgo con un semáforo: bajo de 1 a 6, medio de 8 a
   12 y alto de 15 a 25 (@tbl:riesgos-analisis). El diagrama de Pareto de la @fig:pareto-riesgos ordena los riesgos por
   exposición para concentrar el esfuerzo en los que más pesan.
4. **Respuesta.** Cada riesgo tiene una estrategia (evitar, mitigar, transferir o aceptar), un plan de mitigación que
   se ejecuta de antemano, un plan de contingencia para el caso de que el riesgo ocurra y un responsable
   (@tbl:riesgos-respuesta).
5. **Monitoreo.** Cada riesgo tiene un disparador observable (@tbl:riesgos-analisis); la mayoría son pruebas
   automatizadas que corren en cada compilación y en el CI, de modo que el monitoreo de los riesgos técnicos es
   continuo. Los riesgos organizacionales se revisan al cerrar cada fase comparando el plan con la ejecución real
   (sección 6). La evidencia de cada mitigación (archivo, prueba o commit) la comprueba
   `scripts/reporte/verificar_trazabilidad.py`, y el generador del documento se detiene si alguna no existe.

## Registro de riesgos

<!-- incluir: generado/riesgos.md -->

## Riesgo inherente

La @fig:matriz-riesgos muestra el mapa de calor con la exposición inherente de cada riesgo.

![Mapa de calor de los riesgos por probabilidad e impacto inherentes.](img/generadas/matriz_riesgos.png){#fig:matriz-riesgos nota="El número de la esquina de cada celda es la exposición P × I; verde: bajo, amarillo: medio, rojo: alto. Fuente: docs/reporte/datos/riesgos.json; elaboración propia con scripts/reporte/riesgos.py."}

Tres riesgos empiezan en nivel alto: un solo integrante para los dos roles (R06, exposición 20), el plazo corto (R07,
16) y el desbordamiento de la pila de llamadas (R02, 15)<!-- fuente: salida de scripts/reporte/riesgos.py -->. Los otros
diez quedan en nivel medio; ninguno empieza en nivel bajo, lo que refleja un proyecto corto con exigencias técnicas
altas.

La @fig:pareto-riesgos ordena los riesgos por exposición inherente.

![Diagrama de Pareto de la exposición inherente.](img/generadas/pareto_riesgos.png){#fig:pareto-riesgos nota="Barras: exposición de cada riesgo; línea: porcentaje acumulado; línea punteada: 80 %. Fuente: docs/reporte/datos/riesgos.json; elaboración propia."}

La exposición está repartida: se necesitan 10 de los 13 riesgos para acumular el 80 % (83.1 %) de la exposición
total<!-- fuente: salida de scripts/reporte/riesgos.py -->. No hay unos pocos riesgos dominantes, por eso cada riesgo
recibió una respuesta propia en lugar de concentrar el esfuerzo en dos o tres.

## Riesgo residual

La @fig:matriz-riesgos-residual ubica cada riesgo después de su respuesta; debajo de cada identificador aparece el cambio
de exposición, de inherente a residual.

![Mapa de calor del riesgo residual con el cambio de exposición de cada riesgo.](img/generadas/matriz_riesgos_residual.png){#fig:matriz-riesgos-residual nota="Bajo cada identificador: exposición inherente → exposición residual. Fuente: docs/reporte/datos/riesgos.json; elaboración propia."}

Después de la respuesta no queda ningún riesgo alto: 11 quedan en nivel bajo y 2 en nivel medio<!-- fuente: salida de scripts/reporte/riesgos.py -->.
Los dos que siguen en nivel medio son los organizacionales R06 (exposición 12) y R07 (9): dependen de la persona y del
calendario, no del código, y la automatización (CI, verificadores y generador del documento) reduce el trabajo manual
sin eliminarlo. El riesgo de pérdida del código (R08) bajó a nivel bajo al publicar la rama `main` en GitHub, donde el
CI corrió con éxito sobre el commit `99103e0`<!-- fuente: docs/reporte/fuentes/ci.txt -->.

## Concurrencia en la sesión web compartida (R13)

La versión web mantiene una sola sesión de demostración en memoria que comparten todas las peticiones. Dos peticiones
simultáneas sobre las mismas estructuras (por ejemplo, dos despachos) podrían desencolar el mismo pedido o dejar
contadores incoherentes. La mitigación es un `SemaphoreSlim(1, 1)` en `SesionDemo`: cada petición ejecuta su operación
completa antes de que entre la siguiente. La evidencia es doble. La prueba
`Despachar_VeintePeticionesConcurrentes_NoCorrompenElEstado` lanza 20 despachos simultáneos y comprueba que los 20
folios son distintos y que los contadores cuadran. Además, al quitar el candado (mutación 8 de
`docs/reporte/fuentes/mutaciones.md`) la prueba falla con `TransicionEstadoInvalidaException`: «El pedido 9 no puede
pasar de Despachado a Despachado»<!-- fuente: docs/reporte/fuentes/mutaciones.md -->.
