# Fundamentación

## Diagnóstico de la situación

> **CASO SIMULADO.** La organización descrita en esta sección es una paquetería tipo de Monclova, Coahuila, construida
> con fines académicos. No se entrevistó a una empresa real ni se aplicaron encuestas: el diagnóstico se basa en la
> problemática que plantea la guía del proyecto integrador y en el análisis del proceso típico de una paquetería
> pequeña. Los instrumentos de recolección se diseñaron completos (Anexo A) para aplicarse en un caso real; aquí no se
> reportan respuestas ni estadísticas porque no existen.

### La organización tipo

La organización es una paquetería local que recibe envíos en un mostrador, los guarda en un almacén y los reparte en la
ciudad con una flota pequeña de vehículos propios. Atiende a particulares y a pequeños comercios que venden en línea y
necesitan entregar en la misma ciudad. Su estructura es mínima: un encargado de almacén que recibe y registra los
pedidos, un despachador que decide el orden de salida y reparte la carga, transportistas que hacen las entregas y un
supervisor (con frecuencia el propio dueño) que revisa los resultados y resuelve los errores. Para fines del escenario
económico se suponen 3 vehículos, 300 envíos diarios y 26 días hábiles al mes
(SUPUESTO)<!-- fuente: docs/reporte/supuestos/costo_beneficio.json -->.

### Proceso actual de envíos (AS-IS)

El proceso actual es manual y se apoya en hojas de control en papel:

1. El cliente solicita el envío en el mostrador y entrega sus paquetes.
2. El encargado de almacén anota el pedido en la hoja del día y escribe a mano un número de guía en cada paquete.
3. El despachador revisa las hojas y decide de memoria qué sale primero; los pedidos urgentes se separan solo si alguien
   los recuerda.
4. El despachador reparte los paquetes entre los vehículos «a ojo», sin sumar el peso de cada carga ni compararlo con
   la capacidad del vehículo.
5. Cada transportista elige su ruta por costumbre y visita los domicilios; si una entrega falla, regresa el paquete sin
   anotar el motivo.
6. Cuando un cliente pregunta por su envío, el encargado busca la guía hoja por hoja.

La sección 3.1 modela este proceso con un diagrama de actividades con carriles y lo contrasta con el proceso propuesto.

### Problemática

Del análisis del proceso se desprenden cinco problemas, que coinciden con los que plantea la guía del proyecto:

- **Priorización manual.** El orden de salida depende de la memoria del despachador; un pedido urgente puede quedar
  detrás de uno ordinario.
- **Búsqueda lenta de guías.** Sin un índice, localizar una guía exige recorrer todas las hojas: el tiempo crece con el
  número de envíos.
- **Rutas sin optimizar.** La ruta se elige por costumbre, sin conocer las distancias de la red vial ni los sentidos de
  las calles, lo que aumenta los kilómetros recorridos.
- **Falta de trazabilidad y de reversibilidad.** No queda registro de quién hizo qué ni cuándo, y un error (una
  cancelación o una carga equivocada) no se puede deshacer de forma controlada.
- **Mala asignación de la carga.** Al repartir la carga sin conocer pesos ni capacidades, unos vehículos salen
  sobrecargados y otros casi vacíos.

### Árbol de problemas

El árbol de problemas organiza la problemática en causas, problema central y efectos (Ortegón et al., 2005). La
@fig:arbol-problemas lo presenta.

![Árbol de problemas de la paquetería del caso simulado.](img/generadas/arbol_problemas.png){#fig:arbol-problemas nota="Abajo, las causas (en azul) y sus causas raíz; al centro, el problema central (en rojo); arriba, los efectos (en naranja). Elaboración propia con Graphviz (docs/amsi/diagramas/arbol_problemas.dot)."}

El problema central es la gestión manual e ineficiente de los envíos. Sus cinco causas directas comparten una raíz: la
información vive en papel y en la memoria de las personas, sin estructura que permita ordenarla, buscarla o auditarla.
Los efectos son económicos (más combustible y reentregas), operativos (vehículos mal aprovechados) y de servicio
(clientes insatisfechos y errores sin rastrear). La conclusión orienta el resto del trabajo: cada causa se corresponde
con una estructura de datos y un proceso del sistema propuesto (cola de prioridad, tabla hash y árbol AVL, grafo con
Dijkstra, bitácora con pilas de deshacer y asignación best-fit).

### Diagrama de Ishikawa

El diagrama de causa y efecto agrupa las causas en categorías (Ishikawa, 1985). Se usaron las 6M, adaptadas a una
empresa de servicios: métodos, mano de obra, medición, medio ambiente, materiales (que en un servicio son la
información) y máquinas (la tecnología). La @fig:ishikawa lo presenta.

![Diagrama de Ishikawa del problema de los envíos.](img/generadas/ishikawa.png){#fig:ishikawa nota="Categorías 6M adaptadas a servicios. Elaboración propia con matplotlib (scripts/amsi/diagramas.py)."}

Las categorías con más causas son métodos e información: la empresa no tiene procedimientos para priorizar, rutear ni
deshacer, y su información carece de índice. Las causas de mano de obra (dependencia del despachador) son consecuencia
de las anteriores, no un problema de desempeño de las personas. Por eso la solución es un sistema de información y no
solo capacitación.

### Análisis FODA

El análisis FODA contrasta los factores internos (fortalezas y debilidades) con los externos (oportunidades y
amenazas). La @fig:foda lo presenta.

![Análisis FODA de la paquetería del caso simulado.](img/generadas/foda.png){#fig:foda nota="Arriba, los factores internos; abajo, los externos. Elaboración propia con matplotlib (scripts/amsi/diagramas.py)."}

La combinación de debilidades internas (procesos manuales y sin indicadores) con la oportunidad del comercio
electrónico, que aumenta el volumen de envíos locales, y la amenaza de competidores con plataformas digitales, justifica
invertir en un sistema de información. Las herramientas de software libre y la disponibilidad de practicantes reducen el
costo de esa inversión, como se cuantifica en la sección 2.5.

### Instrumentos de recolección

Para un caso real se diseñaron tres instrumentos, completos en el Anexo A:

- **Guía de entrevista semiestructurada al encargado de almacén:** 18 preguntas sobre el registro, la priorización, la
  búsqueda de guías, la asignación de carga y el manejo de errores.
- **Cuestionario a transportistas:** 15 reactivos (opción múltiple y escala de Likert de 5 puntos) sobre rutas,
  entregas fallidas y carga de los vehículos.
- **Lista de cotejo para la observación directa:** 16 criterios observables del proceso de recepción, despacho y
  salida a ruta, con columnas de cumplimiento y observaciones.

Los instrumentos se alinean con la problemática: cada pregunta o criterio corresponde a una de las cinco causas del
árbol de problemas, como indica la columna «Causa» de cada tabla del anexo.
