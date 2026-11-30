# Resumen ejecutivo

**Problema.** Una empresa de paquetería de una ciudad mediana recibe pedidos más rápido de lo que puede atenderlos.
Necesita recibirlos en orden de llegada, despacharlos según su urgencia, cargarlos en una flota de capacidad limitada
sin que un pedido menos urgente adelante a uno más urgente, calcular rutas mínimas sobre una red vial con calles de un
solo sentido, localizar cualquier guía al instante y auditar cada operación con la posibilidad de deshacerla.

**Solución.** Se desarrolló una plataforma en C# sobre .NET 10, organizada en siete proyectos por capas (estructuras,
dominio, servicios, consola, web, banco de pruebas y pruebas). Tiene dos capas de presentación sobre los mismos
servicios: una aplicación de consola con menús y demostración guiada, y una versión web local (API mínima de ASP.NET
Core con HTML, CSS y JavaScript puros en `http://localhost:5080`, sin internet) que anima el montículo de despacho,
Dijkstra sobre el mapa de la red y las pilas de auditoría con los estados que calcula C#. La restricción central del proyecto es que
ninguna funcionalidad usa colecciones de la biblioteca estándar: todas las estructuras de datos se implementaron desde
cero con nodos enlazados por referencias o arreglos propios, y la regla se verifica al compilar con un analizador que
rechaza `List<T>`, `Dictionary<,>`, `PriorityQueue<,>`, `Array.Sort` y LINQ.

**Estructuras clave.** Una cola de prioridad con montículo binario despacha por urgencia; dos pilas enlazadas
implementan deshacer y rehacer; una cola circular (capacidad fija de 50) o una cola enlazada (sin límite) forman el
buffer de recepción<!-- fuente: src/Logistica.Servicios/Composicion/SistemaLogistica.cs (CapacidadBufferEstatico) -->; una tabla
hash con dispersión FNV-1a y un árbol AVL indexan las guías; un grafo ponderado con lista de adyacencia y el algoritmo
de Dijkstra calculan las rutas; QuickSort de tres vías, MergeSort y HeapSort ordenan los lotes.

**Resultados principales.**

- **Pruebas:** 1063 pruebas automatizadas, todas correctas, de ellas 31 de la versión web (integración HTTP,
  concurrencia y archivos estáticos)<!-- fuente: docs/reporte/fuentes/pruebas.txt y resultados_pruebas.tsv -->.
- **Cobertura:** 96.7 % de líneas y 93.3 % de ramas<!-- fuente: docs/reporte/fuentes/cobertura.txt -->.
- **Ordenamiento:** con 100,000 paquetes aleatorios, QuickSort tardó 27.7 ms de CPU y la referencia `Array.Sort` de
  .NET 28.1 ms<!-- fuente: benchmark/resultados/resumen.md -->.
- **Búsqueda:** con 100,000 guías, la tabla hash resolvió cada búsqueda en 219 ns contra 598,660 ns de la búsqueda
  secuencial<!-- fuente: benchmark/resultados/resumen.md -->.
- **AVL contra ABB simple:** con guías consecutivas, el árbol binario de búsqueda simple degeneró en una lista de altura
  50,000, mientras que el AVL mantuvo altura 17 con 100,000 guías<!-- fuente: benchmark/resultados/resumen.md -->.
- **Dijkstra:** resolvió un grafo de 50,000 vértices y 200,000 aristas en 47.8 ms de CPU, con un ajuste
  c·(V+E)·log₂V de R² = 0.9904<!-- fuente: benchmark/resultados/resumen.md -->.
- **Memoria:** tras 2,000 ciclos de vida de pedidos sobre el mismo contexto, la memoria no explicada por diseño fue de
  7.7 B por ciclo en Debug y −3.0 B en Release, frente a umbrales de 68 y 64 B por
  ciclo<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt y salidas_pruebas_release.txt -->.

- **Ingeniería de software:** 26 requerimientos funcionales y 12 no funcionales trazados a pruebas y endpoints reales,
  13 riesgos cuantificados y, en un escenario económico hipotético, un VPN a 12 meses de 43,076.37
  MXN<!-- fuente: docs/reporte/datos/requerimientos.json, datos/riesgos.json y fuentes/costo_beneficio.txt -->.

**Conclusión.** Las estructuras implementadas desde cero resuelven cada necesidad del dominio con la complejidad
esperada, lo que confirman tanto las pruebas como el análisis empírico. Las pocas desviaciones respecto de la teoría
se explican por la jerarquía de memoria caché y se documentan en la sección de resultados. La eficiencia del sistema
depende de elegir la estructura correcta para cada operación: búsqueda exacta, orden, prioridad o caminos mínimos.

**Trabajo individual.** La guía contempla equipos de dos integrantes; este proyecto se desarrolló de forma individual y el alumno asumió las responsabilidades de los roles A y B.

Video demostrativo: {{video_url}}
