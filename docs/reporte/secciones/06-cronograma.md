# Planificación: alcance, cronograma y presupuesto

La planificación sigue las áreas de alcance, cronograma, costo y recursos de la guía del PMBOK (Project Management
Institute, 2017): la estructura de desglose del trabajo (EDT) define el alcance, la red de actividades con el método de
la ruta crítica (CPM) fija la secuencia y la duración, el diagrama de Gantt compara el plan con la ejecución real, la
matriz RACI asigna responsabilidades y el presupuesto por fase traduce las horas a costo.

## Estructura de desglose del trabajo

El proyecto integrador se planeó en siete fases entre el 27 de noviembre y el 2 de diciembre de 2026, más una fase
extra no planeada, la versión web (W1 y W2)<!-- fuente: docs/reporte/supuestos/cronograma.json -->. Está pensado para
dos integrantes con roles complementarios; en este caso un solo alumno asumió ambos:

- **Rol A, estructuras de datos y algoritmos:** TDAs desde cero, complejidad, trazas, ordenamiento y banco de pruebas.
- **Rol B, ingeniería de software:** dominio, servicios, consola y web, pruebas de integración, CI y documentación.

La @fig:edt descompone el proyecto en sus fases y, bajo cada fase, en los paquetes de trabajo de cada rol y el
entregable que cierra la fase.

![Estructura de desglose del trabajo (EDT).](img/generadas/edt.png){#fig:edt nota="El nivel 1 son las fases; x.1 y x.2, los paquetes de trabajo de los roles A y B; x.3 (en verde), el entregable de la fase. Fuente: docs/reporte/supuestos/cronograma.json; elaboración propia con scripts/reporte/diagramas/analista.py."}

La EDT tiene 8 fases y 24 paquetes de trabajo; cada fase termina en un entregable verificable (un commit con su
código y sus pruebas), lo que permite usar el historial de git como evidencia del avance. La @tbl:actividades detalla
las actividades de los dos roles por fase.

## Red de actividades y ruta crítica

Las dependencias siguen la arquitectura por capas: los servicios de las fases 3 a 5 requieren las estructuras de la
fase 2, la red (fase 5) requiere también el despacho (fase 3), la versión web requiere el despacho y la red, y el
cierre (fase 7) requiere todas. Con las horas estimadas de cada fase como duración, el método de la ruta crítica
calcula el inicio y el fin más tempranos (ES, EF) y más tardíos (LS, LF) de cada fase, y su holgura H = LS − ES
(@tbl:cpm). La @fig:pert dibuja la red.

![Red de actividades con el método de la ruta crítica.](img/generadas/pert.png){#fig:pert nota="Cada nodo muestra ES, duración y EF arriba, y LS, holgura y LF abajo, en horas. En rojo, la ruta crítica. Fuente: docs/reporte/supuestos/cronograma.json y costo_beneficio.json; elaboración propia con scripts/reporte/gantt.py."}

La ruta crítica es F1 → F2 → F3 → F5 → F7 y dura 72 horas estimadas<!-- fuente: salida de scripts/reporte/gantt.py -->:
cualquier retraso en la viabilidad, los TDAs, el despacho, la red o el cierre retrasa todo el proyecto. El catálogo
(F4) tiene 16 horas de holgura, el ordenamiento masivo (F6) 14 y la versión web 6; por eso esas fases pudieron
adelantarse o superponerse sin afectar la fecha de entrega.

## Plan contra ejecución real

Las fechas reales se tomaron de `git log --date=iso`. Cada fase se asocia a sus commits y cada commit cubre el intervalo
desde el commit anterior del repositorio hasta el propio; el primer commit no tiene anterior, así que su intervalo es
solo el instante del commit. Los 18 commits van del 29 de noviembre de 2026 a las 17:37 al 30 de noviembre a las 17:48,
es decir, 24.2 horas de calendario<!-- fuente: salida de scripts/reporte/gantt.py (git log) -->.

<!-- incluir: generado/cronograma.md -->

La @fig:gantt superpone el plan y la ejecución real; las flechas son las dependencias del plan y los rombos, los hitos
(el fin real de cada fase).

![Diagrama de Gantt del plan contra la ejecución real.](img/generadas/gantt.png){#fig:gantt nota="Arriba: barras planeadas (azul; contorno rojo en la ruta crítica), barras reales según git log (naranja) y dependencias. Abajo: acercamiento a las horas de la ejecución real. Fuente: docs/reporte/supuestos/cronograma.json y git log; elaboración propia con scripts/reporte/gantt.py."}

El plan y la ejecución difieren de forma notable (@fig:gantt y @tbl:plan-real):

1. **Desviaciones.** Las fases 1 a 3 terminaron entre 0.7 y 1.7 días después de lo planeado, la fase 5 en la fecha
   planeada, y las fases 4, 6 y 7 antes: 0.2, 1.1 y 2.3 días<!-- fuente: salida de scripts/reporte/gantt.py -->. El
   inicio real fue dos días después del planeado y el cierre, dos días antes.
2. **Compresión.** El plan repartía el trabajo en seis días; la ejecución registrada se concentró en dos (29 y 30 de
   noviembre). Las fases 1 a 6 quedaron registradas entre las 17:37 y las 22:25 del 29 de
   noviembre<!-- fuente: salida de scripts/reporte/gantt.py -->.
3. **Lo que git no registra.** git solo guarda el instante de cada commit. El trabajo previo al primer commit (lectura de
   la rúbrica, diseño y reglas del proyecto) y las pausas no son observables. Por eso las barras reales no equivalen a
   horas trabajadas; por ejemplo, el intervalo de la fase 7 que termina a las 11:15 del 30 de noviembre incluye la
   noche.
4. **Fases superpuestas.** Las estructuras de las fases 4, 5 y 6 (tabla hash, AVL, grafo y ordenamiento) se
   implementaron junto con las de la fase 2, antes que los servicios de la fase 3, porque todas son TDAs de la misma
   capa; la holgura de F4 y F6 en la @tbl:cpm lo permitía.
5. **Fase no planeada.** La versión web (W1 y W2) se agregó al final, del 30 de noviembre a las 11:15 al mismo día a
   las 12:56, sin cambiar la lógica de los servicios<!-- fuente: salida de scripts/reporte/gantt.py -->.

## Responsabilidades

La @fig:raci asigna, para cada fase, quién realiza el trabajo (R), quién rinde cuentas (A, uno por fase), a quién se
consulta (C) y a quién se informa (I).

![Matriz RACI por fase.](img/generadas/raci.png){#fig:raci nota="R: realiza; A: rinde cuentas; C: se le consulta; I: se le informa. SUPUESTO de planeación: los dos roles del alumno los asumió la misma persona. Fuente: docs/reporte/supuestos/cronograma.json; elaboración propia."}

El rol A rinde cuentas de las fases centradas en estructuras (F2, F4 y F6) y el rol B de las demás; los docentes de
ambas asignaturas se consultan en las fases de su materia y se informan en el resto. Como un solo alumno asumió los dos
roles, la matriz documenta la división del trabajo prevista más que una asignación entre personas (riesgo R06 de la
sección 5).

## Presupuesto por fase

La @tbl:horas presenta las horas estimadas por fase y rol: 112 horas en total, 52 del rol A y 60 del rol
B<!-- fuente: docs/reporte/supuestos/costo_beneficio.json -->. Son estimaciones de planeación, no horas medidas; los
intervalos entre commits no sirven como medida por lo explicado en el punto 3. La @fig:presupuesto-fases las convierte
en costo a la tarifa de 55 MXN por hora del escenario de la sección 4.

![Presupuesto de desarrollo por fase y rol.](img/generadas/presupuesto_fases.png){#fig:presupuesto-fases nota="Barras apiladas: rol A (estructuras y algoritmos) y rol B (ingeniería de software). Fuente: docs/reporte/supuestos/costo_beneficio.json; elaboración propia con scripts/reporte/costo_beneficio.py."}

La fase más costosa es la 7 (pruebas, refactorización y cierre, 1,100 MXN), seguida de la 2 (arquitectura y TDAs, 990
MXN)<!-- fuente: docs/reporte/supuestos/costo_beneficio.json -->. La primera la domina el rol B y la segunda el rol A:
el presupuesto refleja que las estructuras se concentran al inicio y la verificación y la documentación al final. El
total, 6,160 MXN, es el costo de desarrollo de la inversión inicial de la sección 4.
