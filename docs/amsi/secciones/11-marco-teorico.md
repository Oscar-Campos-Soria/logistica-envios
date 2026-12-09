## Marco teórico

### Teoría General de Sistemas

La Teoría General de Sistemas concibe un sistema como un conjunto de elementos que interactúan para lograr un objetivo
común, que intercambia materia, energía o información con su entorno y que se regula mediante retroalimentación (von
Bertalanffy, 1968). Sus conceptos se aplican directamente al caso: los **elementos** son las personas, los vehículos,
la red de calles y la información de los pedidos; el **entorno** lo forman los clientes, el comercio electrónico, la
ciudad y el marco legal; las **entradas** son los pedidos, el catálogo de clientes, la red y las órdenes de los
operadores; los **procesos** son la recepción, el despacho priorizado, la indexación de guías, la asignación de carga,
el cálculo de rutas, el reparto y la auditoría; las **salidas** son las guías, los pedidos despachados, las hojas de
ruta y las entregas; y la **retroalimentación** son los indicadores, la bitácora y las entregas fallidas, que vuelven a
alimentar la planeación. La @fig:tgs representa esta lectura.

![El sistema de gestión logística según la Teoría General de Sistemas.](img/generadas/sistema_tgs.png){#fig:tgs nota="Los subsistemas internos corresponden a los procesos del DFD de nivel 1 (sección 3.3). Elaboración propia con Graphviz (docs/amsi/diagramas/sistema_tgs.dot)."}

La figura muestra que la auditoría es el subsistema de control: recibe la operación de los demás (líneas punteadas) y
produce la retroalimentación. En el proceso actual ese subsistema no existe, lo que explica la falta de trazabilidad del
diagnóstico.

### Sistemas de información

Un sistema de información es un conjunto de componentes interrelacionados (personas, procedimientos, datos, software y
hardware) que recolecta, procesa, almacena y distribuye información para apoyar la operación, el control y la toma de
decisiones de una organización (Laudon y Laudon, 2012). Según el nivel de la organización al que sirven, se distinguen
tres tipos clásicos (@tbl:tipos-si).

| Tipo | Propósito | Usuarios | Ejemplo en el caso |
|------------------|------------------|-------------|--------------------------|
| Sistema de procesamiento de transacciones (TPS) | Registrar y procesar las operaciones diarias | Personal operativo | Registro de pedidos, despacho, carga y entregas |
| Sistema de información gerencial (MIS) | Resumir la operación en informes periódicos | Mandos medios | Indicadores del tablero: pedidos por estado, ocupación de la flota |
| Sistema de apoyo a las decisiones (DSS) | Analizar alternativas con modelos | Supervisores y directivos | Ruta mínima (Dijkstra) y elección del vehículo (best-fit) |

: Tipos de sistemas de información y su presencia en el caso. {#tbl:tipos-si}

El sistema del caso es **principalmente un TPS**: su núcleo es registrar y transformar transacciones (cada pedido pasa
por siete estados, y cada operación queda en la bitácora con posibilidad de deshacerse). Incorpora rasgos de MIS, porque
el tablero web resume la operación, y de DSS, porque calcula rutas mínimas y propone la asignación de carga; sin embargo,
esas decisiones se toman sobre la transacción en curso y no sobre datos históricos agregados, que es lo propio de un
DSS completo.

### Ciclo de vida y metodologías de análisis

El ciclo de vida del desarrollo de sistemas (SDLC) ordena el trabajo en etapas: planeación, análisis, diseño,
construcción, pruebas, implantación y mantenimiento (Kendall y Kendall, 2011). Dentro de él, el análisis y el diseño se
pueden abordar con dos familias de metodologías:

- **Análisis estructurado.** Modela el sistema como procesos que transforman flujos de datos. Sus herramientas son el
  diagrama de flujo de datos (DFD) por niveles, el diccionario de datos y las especificaciones de proceso en español
  estructurado, tablas y árboles de decisión. Hay dos notaciones principales: la de Yourdon y DeMarco (procesos como
  círculos) y la de Gane y Sarson (procesos como rectángulos redondeados con su número) (DeMarco, 1979; Gane y Sarson,
  1979; Yourdon, 1989).
- **Análisis y diseño orientados a objetos.** Modela el sistema como objetos que colaboran, con el Lenguaje Unificado de
  Modelado (UML), cuya versión vigente es la 2.5.1 (Object Management Group, 2017), y suele seguir el Proceso Unificado:
  iterativo, guiado por casos de uso y centrado en la arquitectura (Jacobson et al., 1999; Booch et al., 2005).

| Criterio | Análisis estructurado | Análisis orientado a objetos |
|-------------|--------------------------|------------------------|
| Unidad de modelado | Proceso y flujo de datos | Objeto (datos y comportamiento juntos) |
| Herramientas | DFD, diccionario de datos, español estructurado, tablas de decisión | Casos de uso, clases, secuencia, estados, componentes |
| Fortaleza | Claridad para usuarios no técnicos; balanceo verificable entre niveles | Correspondencia directa con el código orientado a objetos |
| Debilidad | Separa datos y procesos; distancia con el diseño OO | Menos intuitivo para describir el negocio a usuarios |
| Uso en este trabajo | Procesos del negocio y datos (secciones 3.3 y 3.4) | Diseño del software (sección 3.5) |

: Comparación de las metodologías de análisis. {#tbl:metodologias}

Se adoptó un **enfoque mixto** (@tbl:metodologias): el análisis estructurado describe el negocio y sus datos en términos
que el personal de la paquetería entiende, y el modelado orientado a objetos describe el software tal como está
programado en C#. La sección 2.4 detalla cómo se combinan.

### Modelado de datos

El modelo entidad-relación (Chen, 1976) representa los datos como entidades con atributos y relaciones entre ellas, con
su cardinalidad. El modelo relacional (Codd, 1970) los representa como tablas con claves primarias y foráneas. La
normalización elimina redundancias aplicando formas normales sucesivas: la primera (1FN) exige valores atómicos sin
grupos repetidos; la segunda (2FN), que cada atributo no clave dependa de toda la clave primaria; y la tercera (3FN), que
ningún atributo no clave dependa de otro atributo no clave (Elmasri y Navathe, 2016).

### Ingeniería de requisitos

La especificación de requisitos de software (ERS) describe qué debe hacer el sistema, sin decir cómo. La práctica
recomendada IEEE 830 organiza la ERS en introducción, descripción general y requisitos específicos (IEEE, 1998); su
sucesora, ISO/IEC/IEEE 29148, mantiene la idea y añade los atributos de calidad de cada requisito: necesario, sin
ambigüedad, completo, consistente, verificable y trazable (ISO/IEC/IEEE, 2018). Las historias de usuario («como
\<rol\> quiero \<acción\> para \<beneficio\>») con criterios de aceptación expresan los mismos requisitos desde el
punto de vista del usuario (Cohn, 2004).

### Calidad del software

La norma ISO/IEC 25010 define el modelo de calidad del producto de software en ocho características: adecuación
funcional, eficiencia de desempeño, compatibilidad, usabilidad, fiabilidad, seguridad, mantenibilidad y portabilidad
(ISO/IEC, 2011). La sección 4.3 evalúa el sistema con ellas.

### Fundamentos algorítmicos del dominio

Las decisiones del sistema se apoyan en cinco estructuras de datos, cuyo detalle está en el reporte técnico del
proyecto integrador (Cormen et al., 2022):

- **Cola de prioridad (montículo binario).** Mantiene el elemento de mayor prioridad en la raíz; insertar y extraer
  cuestan O(log n). Modela el despacho por urgencia.
- **Tabla hash.** Asocia una clave con su valor mediante una función de dispersión; la búsqueda cuesta O(1) en
  promedio. Modela la búsqueda exacta de guías.
- **Árbol AVL.** Árbol binario de búsqueda que se mantiene balanceado con rotaciones (Adelson-Velsky y Landis, 1962);
  búsqueda, inserción y recorrido en orden cuestan O(log n) y O(n). Modela el listado ordenado y los rangos de guías.
- **Grafo ponderado.** Representa la red de calles con nodos (almacenes, centros de acopio y domicilios) y aristas con
  su distancia; las calles de un solo sentido son aristas dirigidas.
- **Algoritmo de Dijkstra.** Calcula los caminos mínimos desde un origen en un grafo con pesos no negativos (Dijkstra,
  1959); con un montículo cuesta O((V + E) log V). Modela el cálculo de rutas.
