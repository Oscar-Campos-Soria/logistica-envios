# Planificación: cronograma, Gantt y presupuesto de tiempo

## Plan

El proyecto integrador se planeó en siete fases entre el 27 de noviembre y el 2 de diciembre de 2026, más una fase
extra no planeada, la versión web (W1 y W2)<!-- fuente: docs/reporte/supuestos/cronograma.json -->. Está pensado para
dos integrantes con roles complementarios; en este caso un solo alumno asumió ambos:

- **Rol A, estructuras de datos y algoritmos:** TDAs desde cero, complejidad, trazas, ordenamiento y banco de pruebas.
- **Rol B, ingeniería de software:** dominio, servicios, consola y web, pruebas de integración, CI y documentación.

La @tbl:actividades reparte las actividades por fase y rol, y la @tbl:plan-real muestra las dependencias y el hito
(entregable) de cada fase. Las dos columnas de responsabilidades de la @tbl:actividades están asignadas al mismo
alumno. Las dependencias siguen la arquitectura por capas: los servicios de las fases 3 a 5 requieren
las estructuras de la fase 2, la red (fase 5) requiere también el despacho (fase 3) y el cierre (fase 7) requiere todas.

## Ejecución real

Las fechas reales se tomaron de `git log --date=iso`. Cada fase se asocia a sus commits y cada commit cubre el intervalo
desde el commit anterior del repositorio hasta el propio; el primer commit no tiene anterior, así que su intervalo es
solo el instante del commit. Los 17 commits van del 29 de noviembre de 2026 a las 17:37 al 30 de noviembre a las 17:03,
es decir, 23.4 horas de calendario<!-- fuente: salida de scripts/reporte/gantt.py (git log) -->.

<!-- incluir: generado/cronograma.md -->

![Gantt: barras planeadas (azul) y reales según git log (naranja), con los hitos como rombos; abajo, acercamiento a las horas de ejecución real.](img/generadas/gantt.png){#fig:gantt width=16cm}

## Plan contra real

El plan y la ejecución difieren de forma notable (@fig:gantt):

1. **Compresión.** El plan repartía el trabajo en seis días; la ejecución registrada se concentró en dos (29 y 30 de
   noviembre). Las fases 1 a 6 quedaron registradas entre las 17:37 y las 22:25 del 29 de
   noviembre<!-- fuente: salida de scripts/reporte/gantt.py -->.
2. **Lo que git no registra.** git solo guarda el instante de cada commit. El trabajo previo al primer commit (lectura de
   la rúbrica, diseño y reglas del proyecto) y las pausas no son observables. Por eso las barras reales no equivalen a
   horas trabajadas. Por ejemplo, el intervalo de la fase 7 que termina a las 11:15 del 30 de noviembre incluye la
   noche.
3. **Fases superpuestas.** Las estructuras de las fases 4, 5 y 6 (tabla hash, AVL, grafo y ordenamiento) se
   implementaron junto con las de la fase 2, antes que los servicios de la fase 3, porque todas son TDAs de la misma
   capa. El reparto (fase 5) se terminó después, a las 00:07 del 30 de noviembre.
4. **Fase no planeada.** La versión web (W1 y W2) se agregó al final, del 30 de noviembre a las 11:15 al mismo día a
   las 12:56, sin cambiar la lógica de los servicios<!-- fuente: salida de scripts/reporte/gantt.py -->.
5. **Cierre en curso.** El bloque de Ingeniería de Software quedó en el commit `1ce8045` (30 de noviembre a las 17:03).
   La revisión final contra la guía oficial (pruebas de escritorio y Anexo A) se hizo después y aún no tiene commit al
   generar este documento, de modo que la fase 7 real se extiende más allá de lo que muestra la gráfica.

## Presupuesto de tiempo

La @tbl:horas presenta las horas estimadas por fase y rol que alimentan el costo de desarrollo de la sección 4: 112
horas en total, 52 del rol A y 60 del rol B<!-- fuente: docs/reporte/supuestos/costo_beneficio.json -->. Son
estimaciones de planeación, no horas medidas; los intervalos entre commits no sirven como medida por lo explicado en el
punto 2.
