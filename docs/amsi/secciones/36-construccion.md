## Construcción y validación del modelo

**Arquitectura.** El modelo se materializó en siete proyectos por capas (@fig:arquitectura): las estructuras de datos
propias en la base, el dominio sobre ellas, los servicios sobre el dominio, y la consola y la web como interfaces que
solo conocen a los servicios.

![Arquitectura por capas del sistema.](img/reutilizadas/arquitectura.png){#fig:arquitectura nota="Las flechas son referencias entre proyectos; las punteadas, las del proyecto de pruebas. Generado desde los .csproj (scripts/reporte/arquitectura.py)."}

Cada elemento de los modelos tiene su lugar en esa arquitectura: los procesos del DFD son servicios, los almacenes son
estructuras de datos, las entidades del modelo ER son las clases del dominio y los estados del pedido son la matriz de
`TransicionesPedido` (@tbl:consistencia, sección 4.1).

**Estructuras de datos clave.** El buffer es una cola circular o enlazada; el despacho, un montículo binario; el
catálogo, una tabla hash y un árbol AVL; la red, un grafo ponderado con Dijkstra; y la auditoría, dos pilas y una
bitácora (@tbl:esquema).

**Evidencia de funcionamiento.** Las 1088 pruebas automatizadas pasan con una cobertura de 96.8 % de líneas y 92.9 % de
ramas<!-- fuente: docs/reporte/fuentes/pruebas.txt y cobertura.txt -->; la @fig:piramide las clasifica por nivel.

![Pruebas por nivel en la última corrida.](img/reutilizadas/piramide_pruebas.png){#fig:piramide nota="Clasificación de docs/reporte/fuentes/resultados_pruebas.tsv por nivel (scripts/reporte/pruebas_graficas.py)."}

La mayoría son pruebas unitarias de las estructuras y del dominio, complementadas con pruebas de propiedad (contra
colecciones nativas usadas como oráculo), de integración (servicios combinados y HTTP en memoria) y de sistema (consola
completa y demostración).

La traza siguiente, tomada de la demostración guiada, muestra el montículo al procesar la recepción: los 30 pedidos
pasan del buffer a la cola y la raíz es el pedido Express más antiguo.

<!-- incluir: generado/traza_monticulo.md -->

La traza de Dijkstra de ALM-01 a DOM-07 muestra cada vértice extraído, las relaciones que mejoran una distancia y las
entradas obsoletas que descarta la eliminación perezosa; la ruta mínima resultante mide 24.0
km<!-- fuente: docs/reporte/fuentes/demo.txt -->.

<!-- incluir: generado/traza_dijkstra.md -->

Ambas trazas coinciden con las especificaciones de proceso de la sección 3.3: el montículo entrega el pedido más urgente
y Dijkstra fija cada distancia al extraer su vértice, sin volver a cambiarla.
