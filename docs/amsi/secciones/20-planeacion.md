# Planeación

## Objetivos

**Objetivo general.** Analizar y modelar el sistema de información de gestión logística de una paquetería local (caso
simulado), con modelos estructurados y orientados a objetos consistentes con el sistema construido, verificados de forma
automática contra su código, antes de la fecha de entrega de la asignatura.

**Objetivos específicos.** Cada objetivo corresponde a un entregable de modelado y es específico, medible, alcanzable,
relevante y con plazo (SMART) (@tbl:objetivos).

| ID | Objetivo específico | Indicador (medible) | Entregable |
|---|---------------------------------|-------------------------------------|-----------|
| OE1 | Diagnosticar la situación del caso con tres herramientas y diseñar tres instrumentos de recolección | 3 figuras de diagnóstico y 3 instrumentos completos | Sección 1.1 y Anexo A |
| OE2 | Especificar los requisitos conforme a IEEE 830 con trazabilidad completa | 31 RF y 12 RNF con criterio de verificación; 10 historias de usuario | Sección 3.2 |
| OE3 | Modelar los procesos con DFD Gane-Sarson balanceados, su diccionario de datos y sus especificaciones de proceso | DFD de niveles 0, 1 y 2 (dos procesos) sin errores de balanceo | Sección 3.3 |
| OE4 | Modelar los datos y normalizarlos hasta 3FN | Modelos de Chen y de pata de gallo; tablas en 1FN, 2FN y 3FN | Sección 3.4 |
| OE5 | Modelar el diseño orientado a objetos con UML 2.5 | Casos de uso, clases, secuencia, actividades, estados, componentes y despliegue | Sección 3.5 |
| OE6 | Verificar la consistencia entre modelos y código y la trazabilidad de los requisitos | 0 faltantes en `scripts/amsi/verificar_modelos.py`; matriz de trazabilidad | Secciones 4.1 y 4.2 |
| OE7 | Evaluar la calidad del sistema con ISO/IEC 25010 | 8 características valoradas con evidencia del repositorio | Sección 4.3 |

: Objetivos específicos, indicadores y entregables. {#tbl:objetivos}

## Justificación

- **Técnica.** Los modelos permiten verificar que el sistema realiza lo que el negocio necesita: cada requisito se
  traza hasta su prueba, y cada nombre de los modelos se comprueba contra el código, lo que evita que la documentación
  se desfase del software.
- **Operativa.** El DFD y los diagramas de actividades describen el proceso en el lenguaje del personal (recibir,
  despachar, cargar, entregar), lo que facilita validar con ellos el proceso propuesto y planear la capacitación.
- **Económica.** En el escenario simulado, el sistema reduce kilómetros, tiempo de despacho y reentregas; su inversión
  se recupera en 1.6 meses con un VPN de 43,076.37 MXN a 12 meses<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->
  (sección 2.5).
- **Social.** Una paquetería local que entrega más rápido y con información confiable mejora el servicio a los pequeños
  comercios de la ciudad que venden en línea y protege los datos de sus clientes conforme a la ley.

## Alcance y limitaciones

**Se modela:** el proceso de envíos de la recepción a la entrega (registro, despacho priorizado, catálogo de guías,
asignación de carga, cálculo de rutas, reparto y auditoría), los datos de clientes, pedidos, paquetes, vehículos y red
vial, y el diseño del software de los siete proyectos de la solución.

**No se modela:** la facturación y los cobros, la nómina, el inventario de insumos, la atención a reclamaciones, la
integración con otras paqueterías ni la operación en varias sucursales.

**Limitaciones de la versión actual:** el sistema es local (la web escucha solo en `localhost`), usa datos ficticios
generados con semilla y guarda el estado en memoria, sin base de datos ni autenticación; la red vial es una red de
ejemplo de 18 nodos y no un mapa real. El caso de la empresa es simulado y sus cifras económicas son supuestos.

## Metodología de trabajo

Se siguió un enfoque mixto: análisis estructurado para los procesos y los datos del negocio, y modelado orientado a
objetos con UML para el diseño del software (sección 1.2). La @fig:metodologia muestra las etapas, alineadas con las
cuatro fases de la asignatura, y las técnicas de cada una.

![Proceso metodológico del trabajo con sus técnicas por etapa.](img/generadas/proceso_metodologico.png){#fig:metodologia nota="Azul: fundamentación y planeación; verde: ejecución; naranja: evaluación. La flecha punteada indica la iteración entre la evaluación y la ejecución. Elaboración propia con Graphviz (docs/amsi/diagramas/proceso_metodologico.dot)."}

La metodología es iterativa: cuando la verificación de la etapa de evaluación encuentra un nombre de método o un flujo
inconsistente, se corrige el modelo de la etapa de ejecución y se vuelve a verificar. Todas las figuras se generan
desde archivos versionados (`docs/amsi/diagramas/*.puml` y `*.dot`, y scripts de `scripts/amsi/`), de modo que un cambio
en el código o en los datos se refleja en el documento al volver a generarlo con `bash scripts/generar_amsi.sh`.

## Estudio de factibilidad

**Factibilidad técnica.** El sistema ya funciona con herramientas libres y maduras (.NET 10, ASP.NET Core, xUnit) en un
equipo portátil de gama media; ordena 100,000 paquetes en 27.7 ms de CPU y calcula Dijkstra en un grafo de 50,000
vértices en 47.8 ms<!-- fuente: benchmark/resultados/resumen.md -->, y sus 1088 pruebas pasan con una cobertura de
96.8 % de líneas<!-- fuente: docs/reporte/fuentes/pruebas.txt y cobertura.txt -->. **Dictamen: factible.**

**Factibilidad operativa.** Los actores están identificados (sección 3.5) y la capacitación estimada es de una sesión de
3 horas por persona apoyada en la demostración guiada (SUPUESTO)<!-- fuente: docs/reporte/supuestos/costo_beneficio.json -->.
La resistencia al cambio se mitiga con la reversibilidad de cada operación (deshacer y rehacer) y con la explicación
visible de cada decisión (trazas del montículo y de Dijkstra en la web). **Dictamen: factible con capacitación.**

**Factibilidad económica.** Se reutiliza el análisis costo/beneficio del proyecto integrador, sobre un **escenario
hipotético** cuyos parámetros son supuestos declarados (@tbl:cb-supuestos). La inversión inicial es de 7,000 MXN y el
beneficio mensual de 4,654.87 MXN; con una tasa de descuento anual de 12 %, el VPN a 12 meses es de 43,076.37 MXN, la
relación beneficio/costo de 5.54 y la recuperación de 1.6 meses<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->.

<!-- incluir: generado/costo_beneficio.md -->

La @fig:flujo-caja muestra el flujo acumulado descontado de los tres escenarios con su punto de recuperación.

![Flujo acumulado descontado a 12 meses en los tres escenarios del caso simulado.](img/reutilizadas/costo_beneficio.png){#fig:flujo-caja nota="Los rombos marcan el punto de recuperación descontado. SUPUESTOS: docs/reporte/supuestos/costo_beneficio.json. Elaboración propia con scripts/reporte/costo_beneficio.py."}

Las tres curvas cruzan el cero dentro del primer semestre: el escenario optimista en 1.0 meses, el base en 1.6 y el
pesimista en 4.5<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->. La @fig:tornado comprueba que la conclusión no
depende de un solo supuesto.

![Sensibilidad del VPN a una variación de ±20 % en cada supuesto.](img/reutilizadas/tornado_vpn.png){#fig:tornado nota="Cada barra va del VPN con el supuesto al 80 % al VPN con el supuesto al 120 %; la línea negra es el VPN base. Elaboración propia con scripts/reporte/costo_beneficio.py."}

Ninguna variación de ±20 % lleva el VPN cerca de cero; los supuestos del ahorro por ruteo son los de mayor efecto. El
punto débil del escenario es el costo de desarrollo, valorado a tarifa de practicante: el VPN llega a cero si ese costo
se multiplica por 7.99<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->. **Dictamen: factible en el escenario
simulado**, a confirmar con datos reales.

## Recursos

**Humanos.** El proyecto prevé dos roles, que asumió el mismo alumno: el rol A (estructuras de datos y algoritmos) y el
rol B (ingeniería de software: dominio, servicios, interfaces, pruebas y documentación); los docentes de las
asignaturas participan como consultados o informados (sección 2.7).

**Materiales.** Equipo de cómputo existente y conexión a internet solo para descargar las herramientas; no se requieren
servidores ni licencias.

**Tecnológicos.** Hardware real de desarrollo: procesador AMD Ryzen 5 3450U con 8 núcleos lógicos, 5.7 GiB de RAM y
Fedora Linux 44<!-- fuente: benchmark/resultados/entorno.txt -->. Software: .NET 10, ASP.NET Core, xUnit, PlantUML,
Graphviz, Python con matplotlib, pandoc y LibreOffice (@tbl:licencias).

**Financieros.** El presupuesto de desarrollo es de 6,160 MXN (112 horas a 55 MXN por hora), más 840 MXN de
capacitación (SUPUESTOS)<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->. La @fig:presupuesto lo desglosa por fase.

![Presupuesto de desarrollo por fase y rol.](img/reutilizadas/presupuesto_fases.png){#fig:presupuesto nota="Barras apiladas por rol. SUPUESTO: horas estimadas por fase (docs/reporte/supuestos/costo_beneficio.json). Elaboración propia."}

La fase más costosa es la de pruebas, refactorización y cierre (1,100 MXN), dominada por el rol B; la segunda es la de
arquitectura y TDAs (990 MXN), dominada por el rol A<!-- fuente: docs/reporte/supuestos/costo_beneficio.json -->.

## Plan de actividades

La estructura de desglose del trabajo (EDT) define el alcance del proyecto en fases, paquetes de trabajo y entregables
(Project Management Institute, 2017). La @fig:edt la presenta.

![Estructura de desglose del trabajo (EDT).](img/reutilizadas/edt.png){#fig:edt nota="Nivel 1: fases; x.1 y x.2: paquetes de trabajo de los roles A y B; x.3 (verde): entregable. Fuente: docs/reporte/supuestos/cronograma.json. Elaboración propia."}

Cada una de las 8 fases termina en un entregable verificable (un commit con su código y sus pruebas), lo que permite
usar el historial de git como evidencia del avance.

La red de actividades con el método de la ruta crítica usa las horas estimadas de cada fase como duración (@fig:pert y
@tbl:cpm).

![Red de actividades con el método de la ruta crítica.](img/reutilizadas/pert.png){#fig:pert nota="Cada nodo muestra ES, duración y EF arriba, y LS, holgura y LF abajo, en horas; en rojo, la ruta crítica. Elaboración propia con scripts/reporte/gantt.py."}

La ruta crítica es F1 → F2 → F3 → F5 → F7 y dura 72 horas estimadas<!-- fuente: salida de scripts/reporte/gantt.py -->;
el catálogo (F4) tiene 16 horas de holgura, el ordenamiento masivo (F6) 14 y la versión web 6, por lo que esas fases
pudieron adelantarse sin retrasar la entrega.

<!-- incluir: generado/cronograma.md -->

El diagrama de Gantt de la @fig:gantt compara el plan con la ejecución real tomada de git.

![Diagrama de Gantt del plan contra la ejecución real.](img/reutilizadas/gantt.png){#fig:gantt nota="Arriba: plan (azul; contorno rojo en la ruta crítica), real según git log (naranja) y dependencias; abajo: acercamiento a las horas reales. Elaboración propia con scripts/reporte/gantt.py."}

La ejecución se concentró en dos días y terminó antes que el plan; las fases 1 a 3 empezaron después de lo previsto y la
fase 7 cerró 2.3 días antes (@tbl:plan-real). La @fig:raci asigna las responsabilidades por fase.

![Matriz RACI por fase.](img/reutilizadas/raci.png){#fig:raci nota="R: realiza; A: rinde cuentas; C: se le consulta; I: se le informa. SUPUESTO de planeación. Elaboración propia."}

El rol A rinde cuentas de las fases centradas en estructuras y el rol B de las demás; como un solo alumno asumió ambos
roles, la matriz documenta la división del trabajo prevista.

## Gestión de riesgos

Se identificaron 13 riesgos reales del proyecto, clasificados como tecnológicos, operativos, organizacionales y legales;
para cada uno se estimaron la probabilidad (P) y el impacto (I) en una escala de 1 a 5, y la exposición P ×
I<!-- fuente: docs/reporte/datos/riesgos.json -->. La @fig:riesgo-inherente los ubica antes de la respuesta.

![Mapa de calor 5 × 5 de los riesgos inherentes.](img/reutilizadas/matriz_riesgos.png){#fig:riesgo-inherente nota="El número de cada celda es la exposición P × I; verde: bajo (1 a 6), amarillo: medio (8 a 12), rojo: alto (15 a 25). Fuente: docs/reporte/datos/riesgos.json; elaboración propia."}

Tres riesgos empiezan en nivel alto: un solo integrante para los dos roles (R06), el plazo corto (R07) y el
desbordamiento de la pila de llamadas (R02)<!-- fuente: salida de scripts/reporte/riesgos.py -->. La @fig:riesgo-residual
muestra el resultado de la respuesta.

![Mapa de calor 5 × 5 de los riesgos residuales.](img/reutilizadas/matriz_riesgos_residual.png){#fig:riesgo-residual nota="Bajo cada identificador: exposición inherente → residual. Fuente: docs/reporte/datos/riesgos.json; elaboración propia."}

Tras la respuesta no queda ningún riesgo alto: 11 quedan en nivel bajo y 2 en nivel medio, los organizacionales R06 y
R07, que dependen de la persona y del calendario<!-- fuente: salida de scripts/reporte/riesgos.py -->. El registro
completo está en las tablas siguientes.

<!-- incluir: generado/riesgos.md -->
