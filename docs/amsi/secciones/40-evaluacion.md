# Evaluación

## Verificación de consistencia entre modelo y código

La consistencia se verifica de forma automática con `scripts/amsi/verificar_modelos.py`, que el generador del documento
ejecuta antes de armarlo y que lo detiene si encuentra un faltante. El script comprueba contra `src/`:

- en los DFD, las clases que implementan cada proceso y almacén, y el **balanceo**: los flujos externos del contexto son
  los del nivel 1, y la frontera de cada nivel 2 son los flujos que el nivel 1 asigna a su proceso padre;
- en los diagramas de secuencia, que cada participante «:Clase» exista y que cada mensaje sea un método declarado en la
  clase que lo recibe;
- en el diagrama de clases, cada clase, atributo, operación y valor de enumeración;
- en los diagramas de estados, que las transiciones sean exactamente las de la matriz del dominio;
- en los componentes, que cada dependencia sea una referencia real entre proyectos;
- en los demás modelos, los métodos, endpoints, campos, estados y textos anotados en sus fuentes.

En la última generación comprobó 248 elementos sin faltantes<!-- fuente: salida de scripts/amsi/verificar_modelos.py -->.
Para confirmar que el verificador detecta errores se cambiaron a propósito, en copias temporales, un mensaje de
secuencia (`DespacharSiguiente` por `DespacharUrgente`), un atributo (`PesoKg` por `PesoGramos`) y un valor de
enumeración; el script reportó los tres faltantes y terminó con código de salida 1. La @tbl:consistencia relaciona cada
elemento modelado con su implementación y con la prueba que lo ejercita.

<!-- incluir: generado/consistencia.md -->

## Trazabilidad de los requisitos

La @fig:trazabilidad sigue cada requisito funcional hasta los modelos (casos de uso y procesos del DFD), el código
(clases) y las pruebas; la @tbl:ers-rf-traza de la sección 3.2 da el detalle.

![Matriz de trazabilidad requisito → modelo → código → prueba.](img/generadas/trazabilidad.png){#fig:trazabilidad nota="Cada celda cuenta los elementos que rastrean al requisito; en rojo, los huecos. Fuente: docs/reporte/datos/requerimientos.json y casos_uso.json; elaboración propia con scripts/amsi/tablas.py."}

Todos los requisitos llegan al código y a sus pruebas. Los huecos están en los modelos y son explicables: siete
requisitos no tienen un proceso en el DFD porque no transforman datos del negocio (ordenar lotes, demostración guiada,
casos de borde, exportación de diagramas, sesión de demostración y las altas y bajas de clientes y vehículos, que son
mantenimiento de catálogos), y la exportación de diagramas (RF-19) tampoco tiene caso de uso porque es una función del
desarrollador y no de un actor del negocio<!-- fuente: salida de scripts/amsi/tablas.py -->. Un DFD de nivel 1 más
amplio podría agregar un proceso de mantenimiento de catálogos.

## Evaluación de la calidad

La @tbl:iso25010 evalúa el sistema con las ocho características de ISO/IEC 25010 (ISO/IEC, 2011).

| Característica | Criterio | Métrica | Evidencia del repositorio | Valoración |
|---------------|-------------------|----------------|---------------------------------------------------|-----------|
| Adecuación funcional | Cada RF implementado y probado | RF con prueba / RF totales | 31 de 31 RF con pruebas; 1088 pruebas correctas<!-- fuente: docs/reporte/fuentes/pruebas.txt --> | Alta |
| Eficiencia de desempeño | Tiempos dentro de la meta de los RNF | Mediana medida contra la meta | Búsqueda de guía en 219 ns; 100,000 paquetes ordenados en 27.7 ms; Dijkstra con 50,000 vértices en 47.8 ms<!-- fuente: benchmark/resultados/resumen.md -->; residual de memoria de 7.6 B por ciclo<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt --> | Alta |
| Compatibilidad | Coexistencia e interoperabilidad | Interfaces sobre los mismos servicios | Consola y web sobre los mismos servicios; API JSON con ProblemDetails; sin recursos de otro origen (`ArchivosEstaticosTests`) | Alta |
| Usabilidad | Prevención de errores del usuario | Entradas inválidas rechazadas sin terminar | 500 líneas de entrada basura en la consola sin terminar el programa; formularios con el campo inválido; no se hicieron pruebas con usuarios | Media |
| Fiabilidad | Tolerancia a fallos y recuperabilidad | Operaciones atómicas y reversibles | Registro atómico con compensación; deshacer y rehacer; 20 peticiones concurrentes sin corromper el estado; CI correcto en el commit `99103e0`<!-- fuente: docs/reporte/fuentes/ci.txt --> | Alta |
| Seguridad | Confidencialidad y control de acceso | Superficie expuesta | Web solo en `localhost` y datos ficticios; sin autenticación ni cifrado | Baja (aceptable solo en esta versión local) |
| Mantenibilidad | Modularidad, analizabilidad y capacidad de prueba | Reglas de métricas de código y cobertura | 0 métodos de más de 40 líneas y 0 tipos de más de 400; 3 métodos con más de 4 parámetros<!-- fuente: docs/reporte/fuentes/metricas.txt -->; cobertura de 96.8 % de líneas y 92.9 % de ramas<!-- fuente: docs/reporte/fuentes/cobertura.txt --> | Alta |
| Portabilidad | Instalabilidad y adaptabilidad | Plataformas en que se ejecuta | .NET 10 multiplataforma; ejecutado en Fedora Linux 44 y en el CI sobre Ubuntu (`.github/workflows/ci.yml`) | Alta |

: Evaluación de la calidad conforme a ISO/IEC 25010. {#tbl:iso25010}

La calidad es alta en seis de las ocho características. La usabilidad queda en nivel medio porque no se evaluó con
usuarios reales, y la seguridad es baja por diseño: la versión actual no tiene autenticación, lo que solo es aceptable
mientras se use en un equipo local con datos ficticios.

## Logros y aspectos a mejorar

La @tbl:logros valora cada objetivo específico de la sección 2.1.

| Objetivo | Resultado | Evidencia |
|-------------|----------|---------------------------------|
| OE1 Diagnóstico e instrumentos | Cumplido | Árbol de problemas, Ishikawa y FODA (sección 1.1); tres instrumentos en el Anexo A |
| OE2 ERS IEEE 830 | Cumplido | 31 RF y 12 RNF con criterio de verificación y trazabilidad; 10 historias de usuario (sección 3.2) |
| OE3 Modelado estructurado | Cumplido | DFD de niveles 0, 1 y 2 balanceados (comprobado), diccionario y especificaciones (sección 3.3) |
| OE4 Modelado de datos | Cumplido | Chen, pata de gallo, normalización hasta 3FN y esquema (sección 3.4) |
| OE5 Modelado orientado a objetos | Cumplido | Casos de uso, clases, secuencia, actividades, estados, paquetes, componentes y despliegue (sección 3.5) |
| OE6 Consistencia y trazabilidad | Cumplido | 248 elementos verificados sin faltantes; matriz de trazabilidad con huecos explicados (secciones 4.1 y 4.2) |
| OE7 Calidad ISO/IEC 25010 | Parcial | Ocho características valoradas; la usabilidad no se midió con usuarios (sección 4.3) |

: Logros por objetivo específico. {#tbl:logros}

**Aspectos a mejorar.** Para pasar del caso simulado a una operación real, el sistema necesitaría: persistencia en una
base de datos relacional con el esquema de la sección 3.4; autenticación y control de acceso por rol; despliegue en un
servidor con HTTPS; una red vial real (por ejemplo, a partir de datos abiertos de calles); ventanas de horario de entrega;
y pruebas de usabilidad con el personal.

## Mejora continua

El proyecto aplicó el ciclo planear-hacer-verificar-actuar (PDCA) de forma continua (Deming, 1986), como muestra la
@fig:pdca.

![Ciclo PDCA aplicado al proyecto.](img/generadas/pdca.png){#fig:pdca nota="El ciclo se lee en el sentido de las agujas del reloj, desde Planear. Elaboración propia con matplotlib (scripts/amsi/diagramas.py)."}

En cada fase se planeó con metas medibles, se construyó con pruebas, se verificó con el CI, la cobertura, el banco de
pruebas y los verificadores, y se actuó sobre los defectos encontrados. Por ejemplo, el verificador de métricas detectó
un método de 42 líneas en la asignación de carga, que se dividió sin cambiar su comportamiento. La @tbl:plan-mejoras
prioriza las mejoras de la sección anterior.

| Prioridad | Mejora | Ciclo PDCA | Indicador de éxito |
|----------|--------------|---------------------------------|-----------------|
| 1 | Persistencia en base de datos | Planear el esquema de la sección 3.4; hacer la capa de datos; verificar con pruebas de integración | Reinicio sin pérdida de pedidos |
| 2 | Autenticación por rol | Planear los roles de los casos de uso; hacer el control de acceso; verificar con pruebas de autorización | Cada endpoint exige el rol de su actor |
| 3 | Despliegue con HTTPS | Planear el servidor; hacer la configuración; verificar con un escaneo de seguridad | Sin puertos expuestos sin cifrado |
| 4 | Red vial real | Planear la fuente de datos abiertos; hacer la importación; verificar Dijkstra en la red real | Rutas válidas en la ciudad |
| 5 | Pruebas de usabilidad | Planear tareas con el personal; hacerlas; verificar tiempos y errores | Tareas sin ayuda en menos de 3 minutos |

: Plan de mejoras priorizado. {#tbl:plan-mejoras}

## Metacognición y reflexión crítica

> *Nota para el autor: esta sección está redactada en primera persona a partir de los hechos del historial de git y de
> los reportes de `docs/reporte/fuentes`; debe revisarse y ajustarse a la experiencia personal antes de entregarse.*

Durante el proyecto desarrollé competencias en tres planos. En el **análisis**, aprendí a describir el mismo sistema
desde dos miradas: la estructurada, con la que el DFD me obligó a preguntarme qué datos entran y salen de cada proceso, y
la orientada a objetos, con la que los diagramas de secuencia me obligaron a nombrar qué objeto hace cada cosa. Al
comparar ambas descubrí que el almacén «flota» es donde se encuentran la asignación y el reparto, algo que en el código
estaba repartido entre varios servicios.

En el **modelado de datos**, la normalización de la hoja de control me hizo ver por qué el código no guarda la prioridad
del pedido: se calcula de sus paquetes, y guardarla sería la dependencia transitiva que la 3FN elimina. También entendí
por qué la versión actual no tiene base de datos: el proyecto exige estructuras propias, y cada tabla del esquema
corresponde a la estructura que resuelve mejor su consulta.

En la **verificación**, la decisión más útil fue no dibujar ningún diagrama a mano. Escribir un verificador que compara
cada nombre de los modelos con el código me dio la confianza de que la documentación no se separa del software, y
comprobé que funciona cambiando nombres a propósito hasta que reportó cada error.

Las dificultades principales fueron de forma más que de contenido. Los diagramas con muchos elementos no cabían legibles
en la página: el DFD de nivel 1 con 31 flujos se encimaba con el trazado automático de Graphviz, y lo resolví
dibujándolo con posiciones fijas; los diagramas de secuencia con diez participantes los dividí en dos partes unidas por
un fragmento «ref»; y PlantUML recortaba las imágenes grandes a 4096 píxeles hasta que subí su límite. En el código, los
defectos que más me enseñaron fueron tres: deshacer una cancelación no devolvía el pedido a la cola (commit `ff15476`),
los pedidos despachados a mano nunca se cargaban (commit `02ab79d`) y la asignación aceptaba un vehículo en ruta (commit
`ad7a8ed`); los tres los encontré escribiendo primero una prueba que fallaba.

Entre las decisiones de modelado descartadas están usar solo UML (habría perdido la claridad del DFD para el personal),
la notación de Yourdon para el DFD (la de Gane-Sarson numera los procesos de forma más visible) y un solo diagrama de
casos de uso (con 23 casos resultaba ilegible, por eso hay uno general y uno por subsistema). Como trabajo futuro,
validaría los modelos con personal real de una paquetería, aplicando los instrumentos del Anexo A.
