# Control de figuras del documento de AMSI

Páginas renderizadas con `pdftoppm -r 110 -png` en `docs/amsi/revision/paginas/` (una imagen por página con figura) y revisadas una por una;
las figuras densas y las de página horizontal se revisaron además a 150 ppp a tamaño real. La letra mínima es la impresa: la letra
mínima del diagrama a su tamaño natural (300 ppp; las capturas, 96 ppp de pantalla) por el factor de escala con que se colocó
(`docs/amsi/revision/anchos_impresos.json`). Las columnas «citada» (antes de la figura), «interpretada» (párrafo después) y
«formato APA» (Figura N en negritas, título en cursiva arriba y Nota. abajo) se comprobaron además de forma automática.

**Corrección global (cierre).** Pandoc reducía toda imagen al ancho de texto de la página vertical (unos 16.6 cm), así que las figuras
colocadas solas en página horizontal se imprimían más chicas de lo planeado y su letra mínima real era menor que la registrada.
`scripts/reporte/ajustar_docx.py` ahora restaura el ancho registrado (21 figuras); `pdfimages -list` confirma anchos de 17 a 24 cm.

**Capturas (figuras 50 a 53).** Son capturas de pantalla: su letra más chica (etiquetas de la interfaz) queda en 5.1 a 6.0 pt aun a
todo el ancho de la página horizontal, por debajo de los 8 pt de los diagramas; los títulos, botones, tablas y el mapa se leen. Se
reasignaron a la figura que de verdad muestran (los archivos tenían nombres cruzados y `flota.png` no era de la web) y son anteriores
a dos correcciones visuales que sus notas declaran. La del tablero (figura 49) sigue pendiente.

| Página | Figura | Título | ¿Legible? | Letra mínima | ¿Notación correcta? | ¿Citada? | ¿Interpretada? | ¿Formato APA? | Corrección aplicada |
|---:|---:|---|:---:|---:|---|:---:|:---:|:---:|---|
| 17 | 1 | Árbol de problemas de la paquetería del caso simulado | sí | 9.0 pt | sí (Árbol de problemas) | sí | sí | sí | — |
| 18 | 2 | Diagrama de Ishikawa del problema de los envíos | sí | 8.0 pt | sí (Ishikawa 6M) | sí | sí | sí | Causas encimadas en las espinas: espinas más separadas y causas en dos líneas. |
| 19 | 3 | Análisis FODA de la paquetería del caso simulado | sí | 8.0 pt | sí (Matriz FODA) | sí | sí | sí | Viñetas desbordaban su cuadrante: ajuste de línea. |
| 21 | 4 | El sistema de gestión logística según la Teoría General de Sistemas | sí | 8.9 pt | sí (TGS (entradas, proceso, salidas, retroalimentación)) | sí | sí | sí | El rótulo de retroalimentación cruzaba el borde del entorno: pasa a un nodo de texto. |
| 34 | 5 | Proceso metodológico del trabajo con sus técnicas por etapa | sí | 9.0 pt | sí (Diagrama de flujo) | sí | sí | sí | Arista sobrante de un clúster corregida. |
| 38 | 6 | Flujo acumulado descontado a 12 meses en los tres escenarios del caso simulado | sí | 8.0 pt | sí (Gráfica de líneas) | sí | sí | sí | — |
| 39 | 7 | Sensibilidad del VPN a una variación de ±20 % en cada supuesto | sí | 8.0 pt | sí (Gráfica de tornado) | sí | sí | sí | — |
| 40 | 8 | Presupuesto de desarrollo por fase y rol | sí | 8.0 pt | sí (Barras apiladas) | sí | sí | sí | — |
| 41 | 9 | Estructura de desglose del trabajo (EDT) | sí | 8.0 pt | sí (EDT) | sí | sí | sí | Verificada a tamaño real en página horizontal: 8 pt legibles. Página horizontal: ancho restaurado a 22.7 cm. |
| 43 | 10 | Red de actividades con el método de la ruta crítica | sí | 8.0 pt | sí (Red CPM (ES, D, EF / LS, H, LF)) | sí | sí | sí | Página horizontal: ancho restaurado a 17.7 cm. |
| 49 | 11 | Diagrama de Gantt del plan contra la ejecución real | sí | 8.0 pt | sí (Gantt) | sí | sí | sí | La leyenda tapaba el hito de F1: se movió abajo a la izquierda; el eje real se acota a los commits de las fases. |
| 50 | 12 | Matriz RACI por fase | sí | 8.0 pt | sí (Matriz RACI) | sí | sí | sí | — |
| 51 | 13 | Mapa de calor 5 × 5 de los riesgos inherentes | sí | 8.0 pt | sí (Mapa de calor P × I) | sí | sí | sí | — |
| 52 | 14 | Mapa de calor 5 × 5 de los riesgos residuales | sí | 8.0 pt | sí (Mapa de calor P × I) | sí | sí | sí | — |
| 60 | 15 | Proceso actual de envíos (AS-IS) con carriles por actor | sí | 8.2 pt | sí (UML 2.5 actividades con carriles) | sí | sí | sí | Página horizontal: ancho restaurado a 19.0 cm. |
| 62 | 16 | Proceso propuesto (TO-BE), parte 1: recepción y despacho | sí | 8.2 pt | sí (UML 2.5 actividades con carriles) | sí | sí | sí | — |
| 64 | 17 | Proceso propuesto (TO-BE), parte 2: asignación de carga y reparto | sí | 8.1 pt | sí (UML 2.5 actividades con carriles) | sí | sí | sí | — |
| 84 | 18 | Diagrama de contexto (DFD de nivel 0) en notación Gane-Sarson | sí | 8.0 pt | sí (DFD Gane-Sarson) | sí | sí | sí | — |
| 86 | 19 | Diagrama de flujo de datos de nivel 1 | sí | 8.0 pt | sí (DFD Gane-Sarson) | sí | sí | sí | Verificada a tamaño real en página horizontal. Página horizontal: ancho restaurado a 22.8 cm. |
| 87 | 20 | DFD de nivel 2 del proceso 2.0 Despacho priorizado | sí | 8.0 pt | sí (DFD Gane-Sarson) | sí | sí | sí | «orden de despacho» y «pedido despachado» se encimaban: rótulos reubicados. |
| 88 | 21 | DFD de nivel 2 del proceso 5.0 Cálculo de rutas | sí | 8.0 pt | sí (DFD Gane-Sarson) | sí | sí | sí | — |
| 95 | 22 | Árbol de decisión de la asignación de carga | sí | 8.3 pt | sí (Árbol de decisión) | sí | sí | sí | Las flechas de regreso cruzaban ramas: un árbol no lleva ciclos; las hojas dicen «seguir con el siguiente». |
| 96 | 23 | Modelo entidad-relación conceptual en notación de Chen | sí | 8.0 pt | sí (ER de Chen) | sí | sí | sí | — |
| 98 | 24 | Modelo lógico en notación de pata de gallo | sí | 8.1 pt | sí (Pata de gallo) | sí | sí | sí | Página horizontal: ancho restaurado a 19.6 cm. |
| 105 | 25 | Diagrama general de casos de uso | sí | 8.0 pt | sí (UML 2.5 casos de uso) | sí | sí | sí | Página horizontal: ancho restaurado a 17.8 cm. |
| 108 | 26 | Casos de uso del subsistema de almacén y despacho | sí | 8.2 pt | sí (UML 2.5 casos de uso) | sí | sí | sí | Página horizontal: ancho restaurado a 18.0 cm. |
| 110 | 27 | Casos de uso del subsistema de ruteo y reparto | sí | 8.2 pt | sí (UML 2.5 casos de uso) | sí | sí | sí | Página horizontal: ancho restaurado a 16.9 cm. |
| 111 | 28 | Casos de uso del subsistema de administración | sí | 8.2 pt | sí (UML 2.5 casos de uso) | sí | sí | sí | La asociación de UC6 cruzaba el título del sistema: «extend» sin rango, UC6 en la misma columna. |
| 116 | 29 | Diagrama de clases del dominio | sí | 8.2 pt | sí (UML 2.5 clases) | sí | sí | sí | Página horizontal: ancho restaurado a 23.4 cm. |
| 119 | 30 | Clases de diseño: colas del paquete de estructuras | sí | 8.0 pt | sí (UML 2.5 clases) | sí | sí | sí | — |
| 120 | 31 | Clases de diseño: árboles de búsqueda | sí | 8.0 pt | sí (UML 2.5 clases) | sí | sí | sí | Nota sin autoría: se completó. |
| 121 | 32 | Clases de diseño: grafo ponderado | sí | 8.0 pt | sí (UML 2.5 clases) | sí | sí | sí | Nota sin autoría: se completó. |
| 122 | 33 | Clases de diseño: servicios de recepción y despacho | sí | 8.0 pt | sí (UML 2.5 clases) | sí | sí | sí | Sin párrafo propio: se agregó la interpretación. Página horizontal: ancho restaurado a 16.4 cm. |
| 125 | 34 | Clases de diseño: servicios de flota y asignación de carga | sí | 8.0 pt | sí (UML 2.5 clases) | sí | sí | sí | Nota sin autoría: se completó. Página horizontal: ancho restaurado a 17.3 cm. |
| 127 | 35 | Clases de diseño: capa web, sesión compartida | sí | 8.0 pt | sí (UML 2.5 clases) | sí | sí | sí | Página horizontal: ancho restaurado a 22.4 cm. |
| 129 | 36 | Secuencia de registrar pedido, parte 1: de la web al servicio de registro | sí | 8.2 pt | sí (UML 2.5 secuencia) | sí | sí | sí | Página horizontal: ancho restaurado a 21.9 cm. |
| 130 | 37 | Secuencia de registrar pedido, parte 2: catálogo y buffer | sí | 8.2 pt | sí (UML 2.5 secuencia) | sí | sí | sí | — |
| 131 | 38 | Secuencia de despachar el pedido más urgente | sí | 8.2 pt | sí (UML 2.5 secuencia) | sí | sí | sí | Se citaba después de aparecer: se citó antes. Página horizontal: ancho restaurado a 20.6 cm. |
| 133 | 39 | Secuencia de asignar la carga a la flota | sí | 8.2 pt | sí (UML 2.5 secuencia) | sí | sí | sí | Se citaba después de aparecer: se citó antes. Página horizontal: ancho restaurado a 18.7 cm. |
| 136 | 40 | Secuencia de calcular la ruta mínima, parte 1: de la web al servicio de ruteo | sí | 8.2 pt | sí (UML 2.5 secuencia) | sí | sí | sí | Sin párrafo propio: se agregó. Página horizontal: ancho restaurado a 17.9 cm. |
| 137 | 41 | Secuencia de calcular la ruta mínima, parte 2: caché y Dijkstra | sí | 8.2 pt | sí (UML 2.5 secuencia) | sí | sí | sí | — |
| 138 | 42 | Diagrama de actividades del ciclo de vida del pedido | sí | 8.2 pt | sí (UML 2.5 actividades) | sí | sí | sí | La línea del bucle cruzaba el rótulo «sí: vuelve a…»: acción backward en el camino de regreso. |
| 139 | 43 | Diagrama de estados del pedido | sí | 8.2 pt | sí (UML 2.5 máquina de estados) | sí | sí | sí | — |
| 140 | 44 | Diagrama de estados del vehículo | sí | 8.2 pt | sí (UML 2.5 máquina de estados) | sí | sí | sí | — |
| 141 | 45 | Diagrama de paquetes de los proyectos del sistema | sí | 8.2 pt | sí (UML 2.5 paquetes) | sí | sí | sí | Página horizontal: ancho restaurado a 23.7 cm. |
| 142 | 46 | Diagrama de componentes con interfaces provistas y requeridas | sí | 8.2 pt | sí (UML 2.5 componentes) | sí | sí | sí | Rótulos de interfaz cruzados por líneas: se quitó Logistica.Tests (lo dice la nota) y se reubicaron las interfaces. |
| 144 | 47 | Diagrama de despliegue | sí | 8.2 pt | sí (UML 2.5 despliegue) | sí | sí | sí | Página horizontal: ancho restaurado a 21.6 cm. |
| 145 | 48 | Mapa de navegación de la versión web | sí | 8.6 pt | sí (Mapa de navegación) | sí | sí | sí | — |
| 146 | 49 | Página Dashboard (#/dashboard) | n/a (recuadro) | — | n/a | sí | sí | sí | Captura del tablero no disponible: recuadro pendiente. |
| 147 | 50 | Página Pedidos (#/pedidos) | parcial: texto principal sí; etiquetas de la interfaz no | 5.1 pt | n/a (captura de pantalla) | sí | sí | sí | Captura reasignada (el archivo dashboard.png muestra Pedidos); página horizontal; nota declara la barra lateral antigua. |
| 149 | 51 | Página Recepción y despacho (#/despacho) | parcial: texto principal sí; etiquetas de la interfaz no | 6.0 pt | n/a (captura de pantalla) | sí | sí | sí | Captura reasignada (pedidos.png muestra Recepción y despacho); página horizontal. |
| 151 | 52 | Página Red y rutas (#/red) | parcial: texto principal sí; etiquetas de la interfaz no | 5.5 pt | n/a (captura de pantalla) | sí | sí | sí | Captura reasignada (despacho.png muestra Red y rutas); página horizontal. |
| 153 | 53 | Página Flota y reparto (#/flota) | parcial: texto principal sí; etiquetas de la interfaz no | 5.5 pt | n/a (captura de pantalla) | sí | sí | sí | Captura reasignada (red.png muestra Flota y reparto); página horizontal; nota declara el defecto «kmnullnull» ya corregido. |
| 155 | 54 | Arquitectura por capas del sistema | sí | 9.8 pt | sí (Diagrama de capas) | sí | sí | sí | — |
| 156 | 55 | Pruebas por nivel en la última corrida | sí | 8.0 pt | sí (Pirámide de pruebas) | sí | sí | sí | — |
| 164 | 56 | Matriz de trazabilidad requisito → modelo → código → prueba | sí | 8.0 pt | sí (Matriz de trazabilidad) | sí | sí | sí | — |
| 167 | 57 | Ciclo PDCA aplicado al proyecto | sí | 8.0 pt | sí (Ciclo PDCA) | sí | sí | sí | El círculo interior tapaba las descripciones: relleno claro, texto negro partido dentro del anillo. |
