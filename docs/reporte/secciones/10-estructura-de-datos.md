# Bloque de Estructura de Datos

El sistema se organiza en siete proyectos por capas. Como muestra la @fig:arquitectura, cada capa conoce solamente a
las de abajo: `Logistica.Estructuras` no depende de nadie y contiene todos los tipos abstractos de datos; el dominio y
los servicios los usan para resolver el problema de la empresa, y las dos capas de presentación (consola y web) usan
los servicios. Las dependencias del diagrama se leyeron de los archivos
`.csproj` reales mediante `scripts/reporte/arquitectura.py`.

![Arquitectura por capas. Las flechas son referencias entre proyectos; las punteadas, las del proyecto de pruebas.](img/generadas/arquitectura.png){#fig:arquitectura width=11cm}

## Justificación técnica de cada estructura

La @tbl:justificacion resume, para cada estructura, qué necesidad del dominio resuelve, dónde está implementada y qué
alternativas se descartaron. Los párrafos que siguen desarrollan las decisiones principales.

| Estructura | Archivo | Problema del dominio | Alternativa descartada y motivo |
|--------------|-------------|-------------------|-------------------------|
| Cola de prioridad (montículo binario mínimo) | `NoLineales/ColaPrioridad.cs` | Despachar por urgencia; cola de Dijkstra | Lista ordenada: insertar cuesta O(n) (medido: 5,643 ms con 50,000 pedidos contra 11.5 ms del montículo) |
| Pila enlazada | `Lineales/Pila.cs` | Historial de deshacer y de rehacer (patrón Command) | Arreglo con índice: igual de eficiente, pero la versión enlazada no reserva memoria por adelantado |
| Cola circular (arreglo fijo) | `Lineales/ColaCircular.cs` | Buffer de recepción estático con contrapresión | Arreglo con corrimiento: desencolar costaría O(n) |
| Cola enlazada | `Lineales/ColaEnlazada.cs` | Buffer de recepción dinámico, sin límite | Cola circular que se redimensiona: copias periódicas de O(n) |
| Lista doblemente enlazada | `Lineales/ListaEnlazada.cs` | Despachados pendientes de carga: entrada por ambos extremos y retiro de un pedido concreto | Cola FIFO simple: no permite devolver al frente ni retirar un elemento intermedio |
| Arreglo dinámico | `Lineales/ArregloDinamico.cs` | Bitácora, carga de cada vehículo, resultados | Lista enlazada: sin acceso por índice O(1) y con más memoria por elemento |
| Tabla hash (encadenamiento, FNV-1a) | `NoLineales/Hash/TablaHash.cs` | Búsqueda exacta de guías, pedidos activos, clientes, caché de rutas | Búsqueda secuencial: O(n) (medido: 598,660 ns contra 219 ns con 100,000 guías) |
| Árbol AVL | `NoLineales/Arboles/ArbolAvl.cs` | Listado ordenado de guías y consultas por rango | ABB simple: degenera con claves consecutivas (altura 50,000) |
| Árbol binario de búsqueda simple | `NoLineales/Arboles/ArbolBinarioBusqueda.cs` | Línea base del banco de pruebas | No se usa en producción por su peor caso O(n) |
| Grafo ponderado (lista de adyacencia) | `NoLineales/Grafos/GrafoPonderado.cs` | Red logística: nodos y calles con distancia | Matriz de adyacencia: O(V²) de memoria y recorrer vecinos en O(V) en una red dispersa |

: Justificación de las estructuras de datos (archivos relativos a `src/Logistica.Estructuras/`). {#tbl:justificacion}

<!-- fuente: benchmark/resultados/resumen.md (cola de prioridad, búsqueda y alturas) -->

**Cola de prioridad.** El despacho siempre atiende el pedido más urgente. Un montículo binario almacenado en un arreglo
ofrece insertar y extraer el mínimo en O(log n) y consultar el frente en O(1). La clave de prioridad de cada pedido es
la tupla (prioridad, fecha de registro, folio), y el montículo agrega un número de secuencia de inserción que lo vuelve
estable: a igual prioridad, sale primero el que entró primero. Cancelar un pedido no lo busca dentro del montículo,
porque eso costaría O(n); se marca como cancelado y se descarta cuando llega al frente (eliminación perezosa). Dijkstra
usa la misma cola con la misma idea: cuando una distancia mejora, se encola una entrada nueva y la anterior se ignora al
salir, lo que evita implementar la operación de disminuir clave.

**Pilas de auditoría.** Cada operación del sistema (despachar, cancelar, asignar a un vehículo, iniciar ruta,
confirmar una entrega, registrar una entrega fallida, finalizar la ruta) es un comando con `Ejecutar` y `Revertir`
(`src/Logistica.Servicios/Auditoria/`). La pila de deshacer guarda los comandos ejecutados y la de rehacer los deshechos;
ejecutar uno nuevo vacía la de rehacer, igual que en un editor de texto. Ambas tienen una capacidad máxima de 500
operaciones<!-- fuente: src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs (CapacidadPorDefecto) -->. Si el
historial está lleno, la operación se rechaza en lugar de descartar en silencio la más antigua: una pila solo permite
quitar la cima, y perder historial sin avisar sería peor para la auditoría. La bitácora es un arreglo dinámico que solo
crece y conserva la traza de todo lo ejecutado, deshecho y rehecho.

**Buffers de recepción.** La interfaz `IBufferRecepcion` (`src/Logistica.Servicios/Despacho/IBufferRecepcion.cs`)
tiene dos implementaciones intercambiables. El buffer estático usa una cola circular de 50 casillas: si se llena,
rechaza el pedido con `DesbordamientoException` (contrapresión) y protege la memoria del sistema. El buffer dinámico usa
una cola enlazada que crece sin límite. El tipo se elige al iniciar y el resto del despacho no cambia.

**Lista doblemente enlazada.** Los pedidos que ya salieron del montículo pero todavía no se suben a un vehículo esperan
en una lista doble. Se eligió en lugar de una cola porque deshacer un despacho debe retirar ese pedido concreto, revertir
una asignación debe devolverlo al frente y una entrega fallida también entra al frente (era de los más urgentes).
Agregar y quitar en ambos extremos cuesta O(1) en la lista doble y no existe en una cola FIFO.

**Tabla hash y árbol AVL.** El catálogo mantiene sincronizados dos índices de las mismas guías. La tabla hash, con
encadenamiento separado, dispersión FNV-1a para cadenas, número de cubetas potencia de 2 y rehash al superar un factor
de carga de 0.75<!-- fuente: src/Logistica.Estructuras/NoLineales/Hash/TablaHash.cs (FactorCargaMaximo) -->, resuelve la
búsqueda exacta en O(1) promedio. El árbol AVL aporta lo que la tabla no puede: recorrer las guías en orden y consultar
un rango en O(log n + k). Se eligió AVL (Adelson-Velsky y Landis, 1962) y no un árbol binario de búsqueda simple porque las guías se emiten
consecutivas (`GUIA-000001`, `GUIA-000002`, ...), y con claves ordenadas el árbol simple degenera en una lista. El banco
de pruebas lo confirma: con 50,000 guías consecutivas el ABB llegó a altura 50,000 y cada búsqueda hizo 27,419.8
comparaciones en promedio, mientras que el AVL tuvo altura 17 con 100,000 guías y 15.8 comparaciones por
búsqueda<!-- fuente: benchmark/resultados/resumen.md -->.

**Grafo ponderado.** La red es dispersa: cada nodo se conecta con pocos vecinos. La lista de adyacencia usa O(V + E)
de memoria y recorrer los vecinos de un nodo cuesta O(grado), mientras que una matriz ocuparía O(V²) siempre. La
implementación guarda los vértices en un arreglo dinámico, traduce cada vértice a su índice con una tabla hash y
mantiene para cada uno una lista enlazada de aristas. Las calles de doble sentido se representan con dos aristas
dirigidas. Sobre esta representación, el algoritmo de Dijkstra (1959) calcula los caminos mínimos desde un origen
cuando los pesos no son negativos, como ocurre con las distancias.

El ciclo de vida del pedido es, a su vez, un grafo dirigido: la @fig:estados-pedido se generó leyendo la matriz de
adyacencia `bool[7, 7]` de `src/Logistica.Dominio/Entidades/TransicionesPedido.cs`, que contiene exactamente 10
transiciones. La @fig:estados-vehiculo muestra los dos estados del vehículo.

![Máquina de estados del pedido (10 transiciones, leídas de la matriz de transiciones del dominio).](img/generadas/estados_pedido.png){#fig:estados-pedido width=16cm}

![Estados del vehículo. En ruta no acepta carga y la asignación best-fit lo ignora.](img/generadas/estados_vehiculo.png){#fig:estados-vehiculo width=9cm}

## Memoria dinámica y referencias

En C# no hay punteros explícitos en el código seguro, pero toda variable de un tipo referencia (una clase) guarda la
dirección de un objeto en el montón (*heap*). Un nodo enlazado es exactamente eso: un objeto con un valor y una o dos
referencias a otros nodos. La pila (`Pila<T>`), la cola enlazada, la lista doble, las cadenas de la tabla hash y los
árboles se construyen así; el enlace `Siguiente` de un nodo cumple el papel que en C cumple un puntero
`struct nodo *siguiente`.

Se distinguen dos regiones de memoria:

- **Montón:** ahí viven los objetos, nodos y arreglos. Las reserva `new` y las libera el recolector de basura.
- **Pila de llamadas:** guarda las variables locales y los marcos de cada llamada. En los algoritmos recursivos (el
  recorrido del AVL, la reconstrucción del camino de Dijkstra, QuickSort), la profundidad de la recursión es espacio de
  esta pila. Por eso QuickSort recurre solo sobre la zona menor: con 1,000,000 de datos ya ordenados, su profundidad
  máxima fue 17<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt -->.

**Por qué se limpian las referencias aunque haya recolector de basura.** El recolector de .NET libera un objeto solo
cuando ya no es alcanzable desde ninguna raíz: variables locales, campos estáticos o registros (Microsoft, s.f.-b). Si una estructura conserva una referencia en una casilla que ya no usa, el objeto sigue alcanzable y
nunca se libera: es una fuga lógica de memoria. Por eso:

- `ArregloDinamico.EliminarEn` y `ColaCircular` ponen en `default` la casilla liberada;
- la pila, las colas y la lista desenlazan el nodo retirado;
- el ABB y el AVL limpian clave, valor e hijos del nodo eliminado.

**Evidencia.**

- **`tests/Logistica.Tests/Estructuras/LiberacionMemoriaTests.cs`** crea objetos, los mete en cada estructura, los
  retira y comprueba con `WeakReference` que el recolector sí los liberó. Cada prueba incluye un control positivo: un
  objeto que sigue dentro de la estructura debe seguir vivo.
- **`tests/Logistica.Tests/Servicios/EstabilidadMemoriaTests.cs`** repite 2,000 veces el ciclo recibir, procesar,
  asignar, deshacer, rehacer, deshacer (descarga) y cancelar sobre el mismo contexto. Mide la memoria viva con
  `GC.GetTotalMemory(true)`, que fuerza una recolección antes de contar (Microsoft, s.f.-c), en los ciclos 200 y 2,000 y descuenta lo que se retiene por diseño: el catálogo conserva cada paquete y la bitácora cada
  registro. El umbral es la mitad de lo que costaría retener un pedido por ciclo, medido en la misma ejecución. Los
  resultados están en la @tbl:estabilidad.

| Configuración | Crecimiento (ciclos 200 a 2,000) | Retenido por diseño | Residual | Residual por ciclo | Umbral |
|-------|--------:|----------:|-------:|-------:|----------:|
| Debug | 1,573,464 B | 408,504 + 1,151,232 B | 13,728 B | 7.6 B | 115,200 B (64 B/ciclo) |
| Release | 1,553,216 B | 408,504 + 1,151,232 B | −6,520 B | −3.6 B | 115,200 B (64 B/ciclo) |

: Prueba de estabilidad de memoria en 2,000 ciclos de vida de pedidos. {#tbl:estabilidad}

<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt y docs/reporte/fuentes/salidas_pruebas_release.txt -->

La prueba sí detecta una fuga. Al eliminar a propósito la línea que retira de la tabla de activos un pedido cancelado,
el residual subió a 199.6 B por ciclo y la prueba falló; la prueba con `WeakReference` reportó "El pedido cancelado del
ciclo 1 sigue retenido"<!-- fuente: docs/reporte/fuentes/mutaciones.md (mutación 1) -->. La @tbl:recursos-memoria
resume la revisión de los recursos del sistema.

| Recurso | Riesgo | Mitigación | Evidencia |
|---|---|---|---|
| Casillas de arreglos (`ArregloDinamico`, `ColaCircular`, montículo) | Retener objetos ya retirados | Poner en `default` la casilla liberada | `LiberacionMemoriaTests`; mutación 4 de `docs/reporte/fuentes/mutaciones.md` |
| Nodos de pila, colas, lista y árboles | Un nodo retirado sigue enlazando a otros | Desenlazar el nodo (anular `Siguiente`, hijos, clave y valor) | `LiberacionMemoriaTests` |
| Tabla de pedidos activos del despacho | Pedidos cancelados que nunca salen | Retirarlos al descartarlos del frente del montículo | `EstabilidadMemoriaTests`; mutación 1 |
| Carga de los vehículos | Pedidos entregados que siguen a bordo | Descargar al confirmar la entrega o la entrega fallida | `PedidosEntregadosPorElReparto_ConLaAuditoriaVaciada_NoQuedanRetenidos` |
| Historial de deshacer y rehacer | Cada operación retiene su pedido | Capacidad máxima de 500; `VaciarHistorial` confirma y suelta las referencias | `ServicioAuditoriaTests` |
| Bitácora de auditoría | Crece sin límite | Por diseño (traza inmutable); guarda solo fecha y texto, no pedidos | Descontada en `EstabilidadMemoriaTests` |
| Caché de rutas | Crecer sin cota | A lo más un resultado por origen; se vacía si cambia la red | `Cache_MilesDeConsultas_NuncaGuardaMasDeUnResultadoPorNodo` |
| `Process` en el banco de pruebas | Identificador del sistema operativo no liberado | Bloque `using` | `src/Logistica.Benchmark/Infraestructura/Medidor.cs` |
| Eventos de C# | Suscripciones nunca retiradas | No se usan eventos; la traza del AVL usa un registro opcional | Búsqueda en `src/` sin resultados |

: Revisión de recursos y memoria. {#tbl:recursos-memoria}

**Buffer estático contra dinámico.** La @tbl:buffers compara los dos buffers de recepción. Las cifras por elemento
son una estimación analítica para el CLR de 64 bits, a partir de los campos de cada clase (encabezado de objeto de
16 B y referencias de 8 B); no son una medición.

| Aspecto | Estático (`ColaCircular`, 50 casillas) | Dinámico (`ColaEnlazada`) |
|---|---|---|
| Reserva inicial | Un arreglo de 50 referencias, reservado completo en el constructor (≈ 424 B) | Ninguna |
| Costo por pedido en espera | 0 B adicionales (la casilla ya existía) | Un nodo: encabezado + valor + `Siguiente` ≈ 32 B |
| Crecimiento | No crece | Un nodo por pedido, sin límite |
| Cuando se llena | `DesbordamientoException`: contrapresión hacia quien registra | No se llena; el límite es la memoria del proceso |
| Al desencolar | Casilla en `default` | Nodo desenlazado |
| Complejidad | O(1) encolar y desencolar; espacio O(capacidad) | O(1) encolar y desencolar; espacio O(n) |

: Comparación de los buffers de recepción. {#tbl:buffers}

<!-- fuente: src/Logistica.Estructuras/Lineales/ColaCircular.cs y src/Logistica.Estructuras/Lineales/ColaEnlazada.cs (estimación analítica) -->

## Análisis de complejidad temporal y espacial

Cada estructura y cada operación pública del proyecto documenta su complejidad en un comentario XML `<remarks>`. Para
no transcribirla a mano, las tablas de esta sección las genera `scripts/reporte/complejidad.py` a partir del archivo de
documentación que produce el compilador (`Logistica.Estructuras.xml`). Incluyen solo los miembros públicos y copian el
texto tal como está en el código. Se usa la siguiente notación: n = elementos, m = cubetas, h = altura, V y E =
vértices y aristas, k = elementos devueltos.

Las observaciones más relevantes son:

- las colas, la pila y la lista enlazada hacen todas sus operaciones de extremo en O(1);
- el arreglo dinámico agrega en O(1) amortizado porque duplica su capacidad;
- el montículo inserta y extrae en O(log n) y se construye en O(n) con `heapify`;
- la tabla hash busca en O(1) promedio y O(n) en el peor caso;
- el AVL garantiza O(log n) incluso en el peor caso, mientras que el ABB simple cae a O(n);
- Dijkstra cuesta O((V + E) log V) con montículo y eliminación perezosa.

<!-- incluir: generado/complejidad.md -->

## Trazas de algoritmos

### Dijkstra en el grafo de Cormen

Para verificar Dijkstra contra un resultado conocido se usa el grafo dirigido del ejemplo de caminos mínimos de Cormen
et al. (2022), con vértices s, t, x, y, z y diez aristas ponderadas
<!-- fuente: tests/Logistica.Tests/Estructuras/Grafos/DijkstraTests.cs (GrafoCormen) -->. La @tbl:traza-cormen es la
traza que imprime el propio algoritmo (`FormatoTrazaDijkstra`): en cada paso extrae el vértice de menor distancia y
relaja sus aristas.

| Paso | Extraído | Distancia | Relajaciones |
|----:|-----:|------:|-------------------------------------|
| 1 | s | 0 | t: ∞ → 10 (mejora); y: ∞ → 5 (mejora) |
| 2 | y | 5 | t: 10 → 8 (mejora); x: ∞ → 14 (mejora); z: ∞ → 7 (mejora) |
| 3 | z | 7 | x: 14 → 13 (mejora) |
| 4 | t | 8 | x: 13 → 9 (mejora) |
| 5 | x | 9 | (sin vecinos por visitar) |

: Traza de Dijkstra desde s en el grafo de Cormen (3 entradas obsoletas descartadas por eliminación perezosa). {#tbl:traza-cormen}

<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt (Traza_GrafoDeCormen_OrdenDeExtraccionSYZTX) -->

Las distancias finales, s = 0, t = 8, x = 9, y = 5 y z = 7, coinciden con las del libro. La prueba
`Calcular_GrafoDeCormen_DistanciasConocidas` las verifica una por una, y `CaminoHacia_GrafoDeCormen_SaX_EsSYTX`
comprueba el camino s → y → t → x. Además, la prueba de propiedad
`Propiedad_50GrafosAleatorios_DistanciasIgualQueFloydWarshallYCaminosValidos` compara Dijkstra contra Floyd-Warshall
en 50 grafos aleatorios: 253,087 pares origen-destino verificados<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt -->.

### Dijkstra en la red de la empresa

La @fig:red-logistica muestra la red de ejemplo de 18 nodos, generada desde el objeto `RedEjemplo` real con la opción
`--exportar-diagramas`. Las calles de doble sentido son aristas bidireccionales y las de un solo sentido, flechas
simples. La ruta mínima de ALM-01 a DOM-07 aparece en rojo. DOM-12 aparece en gris: solo tiene una calle de salida, de
modo que ningún nodo lo alcanza.

![Red logística de ejemplo con la ruta mínima ALM-01 → DOM-07 (24.0 km) en rojo y el domicilio inaccesible DOM-12 en gris.](img/generadas/red_logistica.png){#fig:red-logistica width=16.5cm}

La traza completa tiene 17 pasos y descarta 3 entradas obsoletas<!-- fuente: docs/reporte/fuentes/demo.txt (sección 7) -->.
Un detalle ilustra la eliminación perezosa: en el paso 2 se relaja ACO-01 → ACO-02 con 14.5, que no mejora los 12 que
ACO-02 ya tenía, así que no se encola. En cambio, la distancia a ACO-04 baja de 26.5 a 24.5 en el paso 8, y la entrada
anterior se descarta cuando llega al frente. La @tbl:hoja-ruta es la hoja de ruta que entrega el sistema al
transportista.

| Tramo | Desde | Hasta | Distancia | Acumulado |
|-----:|---------------|---------------|-------:|-------:|
| 1 | ALM-01 (Almacén Central Norte) | ACO-02 (Acopio Colonia Norte) | 12.0 km | 12.0 km |
| 2 | ACO-02 (Acopio Colonia Norte) | ACO-03 (Acopio Zona Industrial) | 7.5 km | 19.5 km |
| 3 | ACO-03 (Acopio Zona Industrial) | DOM-05 (Domicilio Industrial 1) | 3.0 km | 22.5 km |
| 4 | DOM-05 (Domicilio Industrial 1) | DOM-07 (Domicilio Industrial 3) | 1.5 km | 24.0 km |

: Hoja de ruta ALM-01 → DOM-07. {#tbl:hoja-ruta}

<!-- fuente: docs/reporte/fuentes/demo.txt (sección 7) -->

**Reconstrucción recursiva del camino.** Dijkstra no guarda caminos completos, solo el predecesor de cada vértice. El
camino se reconstruye recorriendo los predecesores desde el destino hacia el origen, de manera recursiva para obtenerlo
en el orden correcto sin invertir un arreglo. El caso base es el origen; en cada llamada se reconstruye primero el
camino hasta el predecesor y después se agrega el vértice actual. Cuesta O(L) en tiempo y en pila de llamadas, con L =
vértices del camino (`src/Logistica.Estructuras/NoLineales/Grafos/Algoritmos/ResultadoDijkstra.cs`):

```csharp
private void ReconstruirRecursivo(int vertice, ArregloDinamico<T> acumulado)
{
    if (vertice == _indiceOrigen)
    {
        acumulado.Agregar(_vertices[vertice]); // caso base
        return;
    }

    ReconstruirRecursivo(_predecesores[vertice], acumulado);
    acumulado.Agregar(_vertices[vertice]);
}
```

### Rotaciones del árbol AVL

El factor de balance (fb) de un nodo es la altura de su subárbol izquierdo menos la del derecho; el AVL lo mantiene en
{−1, 0, 1}. La @tbl:traza-avl es la traza de insertar 10, 20, 30, 40, 50 y 25, generada por `TrazaAvl`:

| Paso | Clave | Camino | Rotación | Pivote | Altura |
|----:|----:|-----------|------------|-----:|-----:|
| 1 | 10 | (árbol vacío) | — | — | 1 |
| 2 | 20 | 10 | — | — | 2 |
| 3 | 30 | 10 → 20 | DD en 10 (fb −2) | 20 | 2 |
| 4 | 40 | 20 → 30 | — | — | 3 |
| 5 | 50 | 20 → 30 → 40 | DD en 30 (fb −2) | 40 | 3 |
| 6 | 25 | 20 → 40 → 30 | DI en 20 (fb −2) | 30 | 3 |

: Traza de inserción en el AVL. {#tbl:traza-avl}

<!-- fuente: docs/reporte/fuentes/demo.txt (sección 5) -->

Los factores se calculan así:

- **Inserción de 30:** el nodo 10 queda con subárbol izquierdo vacío (altura 0) y derecho de altura 2, así que su fb es
  0 − 2 = −2. Su hijo derecho, 20, tiene fb −1, del mismo signo: caso derecha-derecha (DD), que se corrige con una
  rotación simple a la izquierda; 20 sube como pivote.
- **Inserción de 50:** el desbalance aparece en 30 (fb −2, hijo 40 con fb −1). Es otra DD y 40 sube.
- **Inserción de 25:** la clave baja por 20 → 40 → 30. La raíz 20 tiene a la izquierda solo a 10 (altura 1) y a la
  derecha el subárbol de 40 (altura 3), así que su fb es 1 − 3 = −2. Pero su hijo derecho, 40, tiene fb +1 (cargado a
  la izquierda por 30 y 25): signos opuestos, caso derecha-izquierda (DI). Se corrige con una rotación doble, primero a
  la derecha en 40 y luego a la izquierda en 20, y el nieto 30 sube a la raíz.

La @fig:avl muestra el árbol final, exportado desde los nodos reales con su factor de balance.

![Árbol AVL final tras insertar 10, 20, 30, 40, 50 y 25; cada nodo muestra clave(fb).](img/generadas/avl_10_20_30_40_50_25.png){#fig:avl width=7cm}

### Tabla hash: dispersión, colisiones y rehash

La traza de la tabla hash inserta las guías GUIA-000001 a GUIA-000012 en una tabla de 8 cubetas iniciales. Para cada
clave se calcula su dispersión FNV-1a de 32 bits; el índice es `dispersión & (m − 1)`, equivalente al módulo porque m
es potencia de 2. Antes de insertar, si n + 1 supera 0.75·m, la tabla duplica sus cubetas y reubica todas las claves
(rehash). La @tbl:traza-hash muestra el resultado.

| Paso | Clave | Dispersión | m | Índice | Colisión | Cadena | Rehash |
|---:|---------|--------|--:|----:|-----:|----:|-----------|
| 1 | GUIA-000001 | 0xB9FA946B | 8 | 3 | no | 1 | — |
| 2 | GUIA-000002 | 0x47F32530 | 8 | 0 | no | 1 | — |
| 3 | GUIA-000003 | 0x6DF59F99 | 8 | 1 | no | 1 | — |
| 4 | GUIA-000004 | 0x2C0203A6 | 8 | 6 | no | 1 | — |
| 5 | GUIA-000005 | 0x52047E0F | 8 | 7 | no | 1 | — |
| 6 | GUIA-000006 | 0xDFFD0ED4 | 8 | 4 | no | 1 | — |
| 7 | GUIA-000007 | 0x05FF893D | 16 | 13 | no | 1 | 8 → 16 (n/m = 0.875) |
| 8 | GUIA-000008 | 0xC40BED4A | 16 | 10 | no | 1 | — |
| 9 | GUIA-000009 | 0xEA0E67B3 | 16 | 3 | no | 1 | — |
| 10 | GUIA-000010 | 0x6385BED3 | 16 | 3 | sí | 2 | — |
| 11 | GUIA-000011 | 0x3D83446A | 16 | 10 | sí | 2 | — |
| 12 | GUIA-000012 | 0x1780CA01 | 16 | 1 | no | 1 | — |

: Traza de inserción en la tabla hash con 8 cubetas iniciales. {#tbl:traza-hash}

<!-- fuente: docs/reporte/fuentes/demo.txt (sección 5) -->

- **Rehash:** la séptima clave lo dispara, porque 7/8 = 0.875 supera 0.75; desde ese paso el índice se calcula con la
  máscara 15.
- **Colisiones:** GUIA-000010 cae en la cubeta 3, ya ocupada por GUIA-000009, y GUIA-000011 en la 10, junto a
  GUIA-000008. Cada una entra al inicio de una cadena que queda con 2 claves.

La tabla termina con n = 12, m = 16, factor de carga 0.75, cadena máxima 2 y un rehash. La @fig:hash muestra las 16
cubetas con sus cadenas.

![Cubetas de la tabla hash tras insertar 12 guías (m = 16); ∅ marca una cubeta vacía.](img/generadas/hash_12_guias.png){#fig:hash width=8cm}

## Ordenamiento

**QuickSort** (`src/Logistica.Estructuras/Ordenamiento/QuickSort.cs`) es el algoritmo principal del proyecto y combina
cuatro técnicas:

1. **Pivote por mediana de tres:** el pivote es la mediana del primer, el central y el último elemento. Con datos ya
   ordenados o en orden inverso, muy comunes con guías consecutivas, elige el valor central y la partición queda
   balanceada.
2. **Partición de tres vías de Bentley y McIlroy (1993):** reacomoda el subarreglo en las zonas menor, igual y mayor
   que el pivote, y solo recurre sobre las zonas menor y mayor. Al ordenar por urgencia hay apenas 2 o 3 valores
   distintos; con dos vías los repetidos degradarían el costo hacia O(n²), con tres vías el costo es O(n log k) para k
   valores distintos.
3. **Corte a inserción:** los subarreglos de 16 elementos o menos se ordenan por inserción, que es más rápida en
   tamaños pequeños<!-- fuente: src/Logistica.Estructuras/Ordenamiento/QuickSort.cs (UmbralInsercion) -->.
4. **Recursión sobre la zona menor:** se recurre solo sobre la zona más pequeña y se itera sobre la más grande, así que
   la profundidad nunca supera log₂ n. Con 1,000,000 de datos ya ordenados, la profundidad fue 17 y se hicieron
   17,065,550 comparaciones<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt -->.

**Por qué se descartó la partición de Dijkstra.** La primera versión usaba la partición de tres vías de Dijkstra (un
solo recorrido de izquierda a derecha). Esa variante manda los mayores al final intercambiándolos uno por uno y deja la
zona derecha con forma de "órgano" (sube y cae al mínimo al final). En esa forma, la mediana de tres elige un pivote casi
mínimo. Medido en las pruebas, con 100,000 datos ya ordenados costaba 10.2·n·log₂ n comparaciones en lugar de
0.85<!-- fuente: src/Logistica.Estructuras/Ordenamiento/QuickSort.cs (remarks) -->. Bentley y McIlroy recorren desde
ambos extremos y conservan ordenadas las zonas de una entrada ya ordenada.

**MergeSort** (`src/Logistica.Estructuras/Ordenamiento/MergeSort.cs`) es estable: en un empate la mezcla toma el
elemento de la mitad izquierda, así que los paquetes con el mismo criterio conservan su orden original. Se usa cuando
el lote se ordena por un segundo criterio. Reserva el arreglo auxiliar una sola vez, O(n), y omite la mezcla cuando las
dos mitades ya están en orden. Por eso, con datos ordenados hace n − 1 comparaciones (99,999 con 100,000 elementos).
**HeapSort** (`src/Logistica.Estructuras/Ordenamiento/HeapSort.cs`; Knuth, 1998) ordena en el mismo arreglo con O(1) de memoria
adicional y garantiza O(n log n) en el peor caso, a cambio de más comparaciones y peor localidad de memoria. La
@tbl:comparaciones-100k compara los tres algoritmos.

| Patrón | QuickSort | MergeSort | HeapSort |
|---|---:|---:|---:|
| aleatorio | 2,503,957 | 1,647,488 | 3,020,359 |
| ordenado | 1,408,203 | 99,999 | 3,112,517 |
| inverso | 1,508,199 | 1,221,423 | 2,926,640 |
| iguales | 200,002 | 99,999 | 299,994 |
| tres valores | 299,614 | 1,362,672 | 2,085,265 |
| órgano | 6,055,568 | 735,709 | 3,053,431 |

: Comparaciones con n = 100,000 (n·log₂ n = 1,660,964). {#tbl:comparaciones-100k}

<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt (TablaDeComparaciones_ParaElReporte) -->

El patrón "órgano" es una debilidad documentada de la mediana de tres: QuickSort hace 6,055,568 comparaciones, unas 3.6
veces n·log₂ n, aunque sigue muy lejos del caso cuadrático. Con tres valores distintos, en cambio, la partición de tres
vías lo reduce a 299,614 comparaciones (0.18·n·log₂ n).

**Peor caso cuadrático con el adversario de McIlroy.** La mediana de tres no elimina el peor caso O(n²), solo lo vuelve
improbable con datos naturales. McIlroy (1999) describió un comparador adversario que decide el resultado de cada
comparación sobre la marcha, de modo que el pivote elegido siempre quede junto a un extremo. La prueba
`Ordenar_EntradaAdversaria_PeorCasoCuadraticoPeroPilaLogaritmica` lo implementa. Con n = 5,000, QuickSort hizo
6,267,395 comparaciones, es decir, 102.0·n·log₂ n y prácticamente n²/4 = 6,250,000: el comportamiento cuadrático queda
demostrado<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt -->. Aún en ese caso la profundidad de recursión
fue de 2, porque la recursión sobre la zona menor protege la pila de llamadas aunque no pueda proteger el número de
comparaciones.

## Banco de pruebas empírico

### Metodología

El banco (`src/Logistica.Benchmark/`) se ejecutó con el entorno de la @tbl:entorno.

| Parámetro | Valor |
|---|---|
| Procesador | AMD Ryzen 5 3450U with Radeon Vega Mobile Gfx (8 núcleos lógicos) |
| Memoria | 5.7 GiB |
| Sistema operativo | Fedora Linux 44 |
| Plataforma | .NET 10.0.11, recolector de estación de trabajo (no de servidor) |
| Configuración | Release |
| Semilla | 20261129 |
| Duración total | 309.2 s |

: Entorno de la corrida publicada del banco de pruebas. {#tbl:entorno}

<!-- fuente: benchmark/resultados/entorno.txt -->

El protocolo de medición de `src/Logistica.Benchmark/Infraestructura/Medidor.cs` es el siguiente:

- **Calentamiento:** una corrida inicial sin medir, que compila con JIT y llena las cachés.
- **Repeticiones:** 7 medidas (3 para los casos cuadráticos)<!-- fuente: src/Logistica.Benchmark/Infraestructura/OpcionesBenchmark.cs y src/Logistica.Benchmark/Escenarios/ContextoBanco.cs -->.
- **Antes de cada repetición:** se preparan los datos fuera del tramo medido y se fuerza una recolección completa
  (`GC.Collect`, `WaitForPendingFinalizers`, `GC.Collect`), para que la basura de una repetición no la pague la
  siguiente.
- **Tiempo:** se mide el de pared y el de CPU del proceso (`Process.TotalProcessorTime`) y se reporta la mediana, que
  es robusta a valores extremos.
- **Comparaciones:** se cuentan con un comparador instrumentado solo en la corrida de calentamiento, para que contarlas
  no altere los tiempos.
- **Tamaños:** n = 10,000, 50,000 y 100,000, y grafos de 1,000 a 50,000 vértices.
- **Casos cuadráticos:** InsercionSort y la lista ordenada no se miden con 100,000; se reporta una estimación c·n²
  extrapolada del último tamaño medido.
- **Búsquedas:** cada medición hace 10,000 búsquedas de guías existentes y 1,000 de inexistentes (una décima parte en
  las estructuras O(n))<!-- fuente: src/Logistica.Benchmark/Escenarios/EscenarioBusqueda.cs -->.

**TieredCompilation desactivado.** El proyecto del banco fija `<TieredCompilation>false</TieredCompilation>`. Con la
compilación por niveles, el JIT ejecuta primero una versión sin optimizar y la reemplaza después (Microsoft, s.f.-a). Con tamaños pequeños,
las primeras repeticiones corrían con código sin optimizar, de modo que n pequeño parecía más lento que n grande y el
tiempo de CPU superaba al de pared<!-- fuente: src/Logistica.Benchmark/Logistica.Benchmark.csproj -->. Sin niveles, todo
se compila optimizado desde la primera llamada.

### Resultados de ordenamiento

La @tbl:ordenamiento-paquete resume el ordenamiento de arreglos de paquetes por peso. La columna comp/teo divide las
comparaciones medidas entre el valor teórico en n = 100,000.

| Patrón | Algoritmo | n = 10,000 | n = 50,000 | n = 100,000 | comp/teo |
|--------|-------------|-------:|-------:|---------:|------:|
| aleatorio | QuickSort | 1.883 | 11.623 | 27.701 | 0.772 |
| aleatorio | MergeSort | 2.412 | 18.355 | 45.908 | 0.992 |
| aleatorio | HeapSort | 3.198 | 25.998 | 69.892 | 1.817 |
| aleatorio | InsercionSort | 276.255 | 10,957.521 | omitido (~44,153) | 0.994 |
| aleatorio | Array.Sort (.NET) | 1.664 | 11.199 | 28.134 | 0.916 |
| ordenado | QuickSort | 0.930 | 8.474 | 24.374 | 0.525 |
| ordenado | MergeSort | 0.185 | 2.855 | 6.106 | 0.060 |
| ordenado | HeapSort | 2.813 | 22.307 | 57.298 | 1.668 |
| inverso | QuickSort | 1.063 | 9.379 | 25.548 | 0.585 |
| inverso | MergeSort | 1.478 | 16.819 | 36.641 | 0.438 |
| urgencia | QuickSort | 0.414 | 2.947 | 7.881 | 0.146 |
| urgencia | MergeSort | 1.382 | 12.243 | 23.565 | 0.634 |
| urgencia | HeapSort | 1.577 | 9.195 | 23.620 | 0.972 |

: Ordenamiento de `Paquete[]`: tiempo de CPU en ms (mediana) y comparaciones medidas entre teóricas. {#tbl:ordenamiento-paquete}

<!-- fuente: benchmark/resultados/resumen.md (sección Ordenamiento, Paquete[]) -->

![Tiempo de ordenamiento con datos aleatorios, con el ajuste teórico de cada algoritmo.](img/benchmark/ordenamiento_tiempo_aleatorio.png){#fig:ord-aleatorio width=15cm}

![Tiempo de ordenamiento con datos ya ordenados.](img/benchmark/ordenamiento_tiempo_ordenado.png){#fig:ord-ordenado width=15cm}

![Tiempo de ordenamiento con datos en orden inverso.](img/benchmark/ordenamiento_tiempo_inverso.png){#fig:ord-inverso width=15cm}

![Tiempo de ordenamiento por urgencia (pocos valores distintos).](img/benchmark/ordenamiento_tiempo_urgencia.png){#fig:ord-urgencia width=15cm}

Las cuatro gráficas de tiempo cuentan la misma historia:

- **Aleatorio (@fig:ord-aleatorio):** QuickSort (27.7 ms) iguala a `Array.Sort` (28.1 ms), MergeSort tarda 45.9 ms y
  HeapSort 69.9 ms.
- **Ordenado (@fig:ord-ordenado):** MergeSort es el más rápido (6.1 ms) porque omite todas las mezclas.
- **Inverso (@fig:ord-inverso):** el orden se repite sin cambios notables.
- **Urgencia (@fig:ord-urgencia):** QuickSort cae a 7.9 ms gracias a la partición de tres vías.

InsercionSort, cuadrático, sale del rango de la gráfica desde n = 50,000. La @fig:ord-comparaciones divide las
comparaciones entre n·log₂ n: las curvas casi horizontales confirman el orden O(n log n). La @fig:ord-patrones compara los
cuatro patrones con 100,000 paquetes.

![Comparaciones medidas divididas entre n·log₂ n: una línea horizontal indica O(n log n).](img/benchmark/ordenamiento_comparaciones.png){#fig:ord-comparaciones width=15cm}

![Ordenamiento de 100,000 paquetes según el patrón de entrada.](img/benchmark/ordenamiento_patrones_100k.png){#fig:ord-patrones width=15cm}

### Resultados de búsqueda, cola de prioridad y Dijkstra

La @tbl:busqueda resume las búsquedas de guías.

| Estructura | Inserción | n = 10,000 | n = 50,000 | n = 100,000 | comp/búsq | Teórico | Altura |
|--------------|---------|------:|------:|------:|------:|------:|-----:|
| TablaHash | — | 52 | 181 | 219 | 0.9 | 1.0 | — |
| ArbolAvl | consecutivas | 259 | 604 | 784 | 15.8 | 16.6 | 17 |
| ArbolBinarioBusqueda | consecutivas | 65,748 | 357,442 | omitido | 27,419.8 | 25,000.0 | 50,000 |
| ArbolAvl | aleatorias | 271 | 657 | 804 | 16.1 | 16.6 | 20 |
| ArbolBinarioBusqueda | aleatorias | 337 | 693 | 1,001 | 20.2 | 16.6 | 42 |
| BusquedaBinaria | — | 291 | 504 | 686 | 16.7 | 16.6 | — |
| BusquedaSecuencial | — | 50,300 | 265,130 | 598,660 | 54,702.5 | 50,000.0 | — |

: Búsqueda de guías: nanosegundos por búsqueda (mediana) y comparaciones por búsqueda en el mayor n medido. {#tbl:busqueda}

<!-- fuente: benchmark/resultados/resumen.md (sección Busqueda) -->

![Nanosegundos por búsqueda (escala logarítmica).](img/benchmark/busqueda_ns.png){#fig:busqueda-ns width=15cm}

![Altura del AVL contra la del ABB simple según el orden de inserción.](img/benchmark/busqueda_alturas.png){#fig:busqueda-alturas width=15cm}

- **@fig:busqueda-ns:** muestra tres órdenes de crecimiento. La tabla hash queda abajo (decenas a cientos de
  nanosegundos); el AVL, el ABB con claves aleatorias y la búsqueda binaria crecen como log n; la búsqueda secuencial y
  el ABB degenerado crecen como n, tres órdenes de magnitud por encima.
- **@fig:busqueda-alturas:** explica el porqué del ABB. Con claves consecutivas su altura es igual a n, mientras que la
  del AVL se mantiene logarítmica (17 con 100,000 claves). Con claves aleatorias el ABB también queda logarítmico
  (altura 42), pero más alto que el AVL (20).

La @tbl:cola-dijkstra resume la cola de prioridad y Dijkstra.

| Caso | Tamaños | Tiempo de CPU (ms, mediana) | Comparaciones | comp/teo |
|---------|---------------|---------------|---------:|------:|
| Montículo | n = 10,000 / 50,000 / 100,000 | 1.857 / 11.510 / 25.632 | 3,059,533 | 1.842 |
| Lista ordenada | n = 10,000 / 50,000 | 95.082 / 5,643.495 | 625,587,286 | 0.500 |
| Dijkstra | V = 1,000 / 5,000 / 10,000 / 50,000 (E = 4V) | 0.291 / 1.854 / 4.716 / 47.805 | — | — |

: Cola de prioridad (encolar y desencolar n elementos) y Dijkstra en grafos aleatorios conexos. {#tbl:cola-dijkstra}

<!-- fuente: benchmark/resultados/resumen.md (secciones Cola de prioridad y Dijkstra) -->

![Montículo binario contra lista ordenada como cola de prioridad.](img/benchmark/cola_prioridad.png){#fig:cola-prioridad width=15cm}

![Dijkstra con montículo y eliminación perezosa, con el ajuste c·(V+E)·log₂V.](img/benchmark/dijkstra.png){#fig:dijkstra width=15cm}

- **@fig:cola-prioridad:** la lista ordenada, con inserción O(n), tardó 5,643 ms con 50,000 elementos, contra 11.5 ms
  del montículo: casi 500 veces más.
- **@fig:dijkstra:** el tiempo de Dijkstra crece cerca de la curva c·(V+E)·log₂V.

### Ajuste teórico

Para cada serie se ajustó por mínimos cuadrados el modelo y = c·f(n) con la función teórica correspondiente. Un R²
cercano a 1 indica que la curva teórica explica los tiempos medidos. Con dos o tres puntos el R² es solo orientativo. La
@tbl:ajustes muestra las series principales.

| Serie | Modelo | c | R² |
|-------------------|-------------|--------:|-----:|
| QuickSort, Paquete aleatorio | c·n·log₂ n | 1.634e-05 | 0.9951 |
| MergeSort, Paquete aleatorio | c·n·log₂ n | 2.685e-05 | 0.9899 |
| HeapSort, Paquete aleatorio | c·n·log₂ n | 4.041e-05 | 0.9812 |
| InsercionSort, Paquete aleatorio | c·n² | 4.380e-06 | 0.9995 |
| Array.Sort, Paquete aleatorio | c·n·log₂ n | 1.645e-05 | 0.9899 |
| QuickSort, int aleatorio | c·n·log₂ n | 9.681e-06 | 1.0000 |
| InsercionSort, Paquete ordenado | c·n | 5.833e-05 | 0.9863 |
| Montículo | c·n·log₂ n | 1.530e-05 | 0.9991 |
| Lista ordenada | c·n² | 2.255e-06 | 0.9989 |
| Dijkstra con montículo | c·(V+E)·log₂ V | 1.207e-05 | 0.9904 |

: Ajuste por mínimos cuadrados de los tiempos de CPU a su complejidad teórica. {#tbl:ajustes}

<!-- fuente: benchmark/resultados/resumen.md (sección Ajustes teoricos) -->

La columna comp/teo de las tablas anteriores compara el conteo de comparaciones, que no depende de la máquina, con la
fórmula teórica:

- **InsercionSort:** 0.994 con datos aleatorios, coincide con n²/4.
- **Búsqueda secuencial:** 54,702.5 comparaciones por búsqueda contra n/2 = 50,000.
- **Búsqueda binaria y AVL:** 16.7 y 15.8 contra log₂ n = 16.6.
- **Tabla hash:** 0.9 comparaciones por búsqueda contra 1.
- **Montículo:** 1.84·n·log₂ n.
- **Lista ordenada:** exactamente 0.5·n², su peor caso.

### Resultados que contradicen la teoría

No todos los resultados siguen la teoría al pie de la letra. Se presentan sin ocultarlos, junto con su explicación.

1. **La tabla hash no es constante en tiempo.** Las comparaciones por búsqueda se mantienen en 0.9, pero el tiempo sube
   de 52 a 219 ns al pasar de 10,000 a 100,000 guías (4.2 veces)<!-- fuente: benchmark/resultados/resumen.md -->. El
   análisis O(1) cuenta operaciones, no fallos de caché. Con 10,000 guías las cubetas, los nodos y las cadenas caben en
   la caché del procesador; con 100,000, cada búsqueda salta a posiciones aleatorias del montón y paga accesos a la
   memoria principal, que son mucho más lentos.
2. **Dijkstra crece más rápido que (V+E)·log V.** El tiempo normalizado por (V+E)·log₂ V debería ser constante, pero
   pasa de 5.50 a 12.31 ns por unidad entre V = 1,000 y V = 50,000<!-- fuente: benchmark/resultados/resumen.md (ns/unidad) -->.
   La @fig:dijkstra lo muestra: los puntos pequeños quedan por debajo del ajuste y el mayor por encima. Con 50,000
   vértices, los arreglos de distancias y predecesores, las listas de adyacencia y el montículo ya no caben en caché, y
   cada relajación toca memoria lejana.
3. **El AVL crece más que log n.** Cuando n crece 10 veces, log₂ n solo pasa de 13.3 a 16.6 (1.25 veces), pero el
   tiempo sube de 259 a 784 ns (3 veces). La causa es la misma: cada nivel del árbol es un nodo en una posición distinta del
   montón. La búsqueda binaria, que hace casi las mismas comparaciones (16.7) sobre un arreglo contiguo, es más rápida
   (686 ns).
4. **HeapSort es el más lento a pesar de ser O(n log n) garantizado.** Hace 1.82·n·log₂ n comparaciones contra 0.77 de
   QuickSort, y su patrón de acceso salta entre posiciones i y 2i + 1 del arreglo, lo que rompe la localidad. Por eso
   tarda 69.9 ms contra 27.7 ms.
5. **Algunas cifras son menores que el teórico, y la teoría lo admite.** MergeSort con datos ordenados hace 0.06·n·log₂ n
   comparaciones (omite las mezclas), y QuickSort por urgencia 0.146 (la partición de tres vías saca los repetidos de
   una vez). La cota teórica es de peor caso o de caso promedio; las optimizaciones aprovechan estructura de la entrada
   que esa cota no supone.

## Pruebas de escritorio

La Fase 3 de la guía pide validar el módulo con pruebas de escritorio. Se hicieron tres, en el formato clásico: paso,
operación, estado de la estructura, variables clave, resultado esperado a mano y resultado obtenido por el programa.

**Cómo se obtuvieron los dos resultados.** Lo esperado se calculó a mano antes de ejecutar el programa y está en
`docs/reporte/datos/escritorio_esperado.json`. Lo obtenido NO se escribió a mano: la opción `--exportar-diagramas`
ejecuta el código real (`src/Logistica.Consola/Diagramas/PruebasEscritorio.cs`) y escribe
`docs/reporte/diagramas/pruebas_escritorio.json`. Para la cola de prioridad toma la traza de `TrazaColaPrioridad`, para
las pilas usa `ServicioAuditoria` y para el buffer las casillas internas de `ColaCircular`. Después,
`scripts/reporte/pruebas_escritorio.py` compara ambos paso por paso y el generador se detiene si alguno difiere. En esta
generación coinciden las 44 filas<!-- fuente: salida de scripts/reporte/pruebas_escritorio.py -->.

El caso de la cola de prioridad mezcla Express y Estándar con horas distintas. El orden esperado es el de la clave de
despacho: primero Express y, a igual prioridad, la hora más temprana. Por eso los tres desencolar devuelven los Express
2, 4 y 6 en su orden de llegada, aunque llegaron intercalados con los Estándar. En la pila se ve que una operación nueva
vacía la pila de rehacer (paso 8). En la cola circular, el índice final da la vuelta a la casilla 0 al llenarse y los
pedidos P6 y P7 ocupan las casillas 0 y 1 que liberaron P1 y P2. Un sexto pedido con la cola llena lanza
`DesbordamientoException` sin modificar nada.

<!-- incluir: generado/pruebas_escritorio.md -->

## Verificación de las estructuras

La batería de pruebas automatizadas (xUnit, `tests/Logistica.Tests/`) tiene 1087 pruebas, todas
correctas<!-- fuente: docs/reporte/fuentes/pruebas.txt -->. Cada estructura tiene pruebas de casos de borde: estructura
vacía, un elemento, duplicados, límites de capacidad y redimensionamiento, y entradas inválidas. La nomenclatura sigue
el formato `Metodo_Escenario_ResultadoEsperado`. La @tbl:cobertura muestra la cobertura medida con coverlet.

<!-- incluir: generado/cobertura.md -->

<!-- fuente: docs/reporte/fuentes/cobertura.txt -->

**Pruebas de propiedad contra colecciones nativas.** Las colecciones de .NET están prohibidas en el código del sistema,
pero se permiten en las pruebas como oráculo: se ejecuta la misma secuencia aleatoria de operaciones sobre la
estructura propia y sobre la nativa, y los resultados deben coincidir en cada paso.

- **Diccionarios:** `Propiedad_20000OperacionesSimultaneas_TresImplementacionesIgualQueDictionary` ejecuta 20,000
  operaciones aleatorias sobre la tabla hash, el AVL y el ABB contra `Dictionary<,>`.
- **Cola de prioridad:** `Propiedad_10000AleatoriosConEncolar_SalenIgualQueArraySort` compara contra `Array.Sort`, y
  otra prueba intercala operaciones contra `PriorityQueue<,>`.
- **Colas FIFO:** se comparan contra `Queue<T>`.
- **Dijkstra:** se compara contra Floyd-Warshall en 50 grafos aleatorios (253,087 pares
  verificados)<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt -->.
- **Invariantes del AVL y del ABB:** se validan tras cada operación aleatoria con `ValidarInvariantes`: orden de árbol
  de búsqueda contra todos los ancestros, altura guardada y factor de balance.

**Pruebas de mutación ("meter un error").** Para comprobar que las pruebas detectan fallas reales, se introdujeron
errores a propósito, se registró la salida y se revirtió el cambio. La @tbl:mutaciones resume algunos casos.

| Error introducido | Detectado por | Resultado observado |
|---|---|---|
| El despacho no retira de la tabla de activos un pedido cancelado | Prueba de estabilidad de memoria | Residual de 199.6 B por ciclo (umbral de 64); "El pedido cancelado del ciclo 1 sigue retenido." |
| `ArregloDinamico.EliminarEn` no limpia la casilla liberada | `LiberacionMemoriaTests` y prueba de reparto | "El objeto 0 sigue vivo: la estructura retiene su referencia."; "El pedido entregado 6 sigue retenido." |
| Una asignación de memoria en cada rotación DD del AVL | `Agregar_SinTraza_LasRotacionesNoAsignanMemoria` | Esperado 73,656 bytes, obtenidos 96,504 |
| Un archivo con `new List<int>()` en `src/` | Paso de verificación del CI | Error con el archivo y la línea; código de salida 1 |

: Pruebas de mutación registradas. {#tbl:mutaciones}

<!-- fuente: docs/reporte/fuentes/mutaciones.md -->

Además, el código pasa la compilación con 0 advertencias (las advertencias se tratan como errores), el analizador de
API prohibidas rechaza cualquier colección nativa y el script `scripts/metricas_codigo.py` no reporta métodos de más de
40 líneas, tipos de más de 400 ni archivos con más de un tipo público<!-- fuente: docs/reporte/fuentes/metricas.txt -->.
