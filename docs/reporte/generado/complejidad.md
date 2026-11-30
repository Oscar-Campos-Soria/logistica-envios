<!-- generado por scripts/reporte/complejidad.py a partir de los <remarks> del XML de documentacion: no editar -->

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `constructor` | Tiempo O(1), espacio O(1) (arreglo de 4 casillas). |
| `constructor (sobrecarga 2)` | Tiempo O(c), espacio O(c), con c = capacidad inicial. |
| `Contar` | Tiempo O(1), espacio O(1). |
| `Capacidad` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `indexador [ ]` | Tiempo O(1), espacio O(1). |
| `Agregar` | Tiempo O(1) amortizado; O(n) en el peor caso, cuando se duplica la capacidad. Espacio O(1) amortizado; O(n) temporal al redimensionar. |
| `InsertarEn` | Tiempo O(n), espacio O(1) amortizado (O(n) temporal si hay que redimensionar). |
| `EliminarEn` | Tiempo O(n), espacio O(1). |
| `Limpiar` | Tiempo O(n), espacio O(1). |
| `ACopiaArreglo` | Tiempo O(n), espacio O(n). |
| `GetEnumerator` | Tiempo O(n) para el recorrido completo, espacio O(1). Lanza InvalidOperationException si la estructura se modifica durante el recorrido. |
: Arreglo dinámico: complejidad por operación (fuente: `src/Logistica.Estructuras/Lineales/ArregloDinamico.cs`). {#tbl:cx-arreglo-dinamico}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Cabeza` | Tiempo O(1), espacio O(1). |
| `Cola` | Tiempo O(1), espacio O(1). |
| `Contar` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `AgregarAlInicio` | Tiempo O(1), espacio O(1). |
| `AgregarAlFinal` | Tiempo O(1), espacio O(1). |
| `VerPrimero` | Tiempo O(1), espacio O(1). |
| `VerUltimo` | Tiempo O(1), espacio O(1). |
| `EliminarPrimero` | Tiempo O(1), espacio O(1). |
| `EliminarUltimo` | Tiempo O(1), espacio O(1). |
| `Contiene` | Tiempo O(n), espacio O(1). |
| `Buscar` | Tiempo O(n), espacio O(1). |
| `IntentarBuscar` | Tiempo O(n), espacio O(1). |
| `Eliminar` | Tiempo O(n) (busqueda) + O(1) (desenlace), espacio O(1). |
| `Limpiar` | Tiempo O(n), espacio O(1). |
| `ACopiaArreglo` | Tiempo O(n), espacio O(n). |
| `GetEnumerator` | Tiempo O(n) para el recorrido completo, espacio O(1). Lanza InvalidOperationException si la lista se modifica durante el recorrido. |
: Lista doblemente enlazada: complejidad por operación (fuente: `src/Logistica.Estructuras/Lineales/ListaEnlazada.cs`). {#tbl:cx-lista-doblemente-enlazada}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `constructor` | Tiempo O(1), espacio O(1). |
| `constructor (sobrecarga 2)` | Tiempo O(1), espacio O(1) (los nodos se crean al apilar, no se reservan por adelantado). |
| `Contar` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `CapacidadMaxima` | Tiempo O(1), espacio O(1). |
| `Apilar` | Tiempo O(1), espacio O(1) (un nodo nuevo). |
| `Desapilar` | Tiempo O(1), espacio O(1). |
| `VerCima` | Tiempo O(1), espacio O(1). |
| `Limpiar` | Tiempo O(1), espacio O(1). Los nodos quedan inalcanzables desde la pila y el recolector de basura los libera; no hace falta recorrerlos porque ningun nodo apunta hacia arriba. |
| `GetEnumerator` | Tiempo O(n) para el recorrido completo, espacio O(1). Lanza InvalidOperationException si la pila se modifica durante el recorrido. |
: Pila enlazada: complejidad por operación (fuente: `src/Logistica.Estructuras/Lineales/Pila.cs`). {#tbl:cx-pila-enlazada}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `constructor` | Tiempo O(capacidad) (el runtime inicializa el arreglo), espacio O(capacidad). |
| `Capacidad` | Tiempo O(1), espacio O(1). |
| `Contar` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `EstaLlena` | Tiempo O(1), espacio O(1). |
| `IndiceFrente` | Tiempo O(1), espacio O(1). Sirve para dibujar el anillo; no cambia el comportamiento FIFO. |
| `IndiceFinal` | Tiempo O(1), espacio O(1). |
| `Casillas` | Tiempo O(capacidad), espacio O(capacidad). |
| `Encolar` | Tiempo O(1), espacio O(1) (no reserva memoria). |
| `Desencolar` | Tiempo O(1), espacio O(1). |
| `IntentarDesencolar` | Tiempo O(1), espacio O(1). |
| `VerFrente` | Tiempo O(1), espacio O(1). |
| `Limpiar` | Tiempo O(n), con n = Contar; espacio O(1). |
| `GetEnumerator` | Tiempo O(n), espacio O(1). Lanza InvalidOperationException si la cola se modifica durante el recorrido. |
: Cola circular: complejidad por operación (fuente: `src/Logistica.Estructuras/Lineales/ColaCircular.cs`). {#tbl:cx-cola-circular}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Contar` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `Encolar` | Tiempo O(1), espacio O(1) (un nodo). |
| `Desencolar` | Tiempo O(1), espacio O(1). |
| `IntentarDesencolar` | Tiempo O(1), espacio O(1). |
| `VerFrente` | Tiempo O(1), espacio O(1). |
| `Limpiar` | Tiempo O(1), espacio O(1): los nodos quedan inalcanzables y los libera el recolector de basura. |
| `GetEnumerator` | Tiempo O(n), espacio O(1). Lanza InvalidOperationException si la cola se modifica durante el recorrido. |
: Cola enlazada: complejidad por operación (fuente: `src/Logistica.Estructuras/Lineales/ColaEnlazada.cs`). {#tbl:cx-cola-enlazada}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `constructor` | Tiempo O(1), espacio O(1). |
| `constructor (sobrecarga 2)` | Tiempo O(n): la mayoria de los nodos estan cerca de las hojas y se hunden pocos niveles (suma de alturas = O(n)), mejor que n inserciones O(n log n). Espacio O(n) (copia del arreglo). |
| `Contar` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `Encolar` | Tiempo O(log n) (altura del arbol); O(n) solo cuando se duplica el arreglo, O(log n) amortizado. Espacio O(1) amortizado. |
| `Desencolar` | Tiempo O(log n), espacio O(1). |
| `IntentarDesencolar` | Tiempo O(log n), espacio O(1). |
| `VerFrente` | Tiempo O(1), espacio O(1). |
| `Limpiar` | Tiempo O(n), espacio O(1). |
: Cola de prioridad (montículo binario): complejidad por operación (fuente: `src/Logistica.Estructuras/NoLineales/ColaPrioridad.cs`). {#tbl:cx-cola-de-prioridad-monticulo-binario}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `constructor` | Tiempo O(m), espacio O(m), con m = numero de cubetas iniciales redondeado a potencia de 2. |
| `Contar` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `CantidadCubetas` | Tiempo O(1), espacio O(1). |
| `FactorCarga` | Tiempo O(1), espacio O(1). |
| `CubetasOcupadas` | Tiempo O(1) (se mantiene incrementalmente), espacio O(1). |
| `LongitudMaximaCadena` | Tiempo O(n + m) (se calcula al consultarla), espacio O(1). |
| `TotalRehashes` | Tiempo O(1), espacio O(1). |
| `indexador [ ]` | Tiempo O(1) promedio (escritura O(1) amortizado por el rehash), O(n) peor caso; espacio O(1) amortizado. |
| `Agregar` | Tiempo O(1) promedio / amortizado (recorre la cadena para detectar duplicados; O(n + m) cuando hay rehash), O(n) peor caso. Espacio O(1) amortizado (un nodo). |
| `Obtener` | Tiempo O(1) promedio, O(n) peor caso; espacio O(1). |
| `IntentarObtener` | Tiempo O(1) promedio, O(n) peor caso; espacio O(1). |
| `Contiene` | Tiempo O(1) promedio, O(n) peor caso; espacio O(1). |
| `Eliminar` | Tiempo O(1) promedio, O(n) peor caso; espacio O(1). |
| `Claves` | Tiempo O(n + m), espacio O(n). |
| `Valores` | Tiempo O(n + m), espacio O(n). |
| `Limpiar` | Tiempo O(m), espacio O(1). |
| `GetEnumerator` | Tiempo O(n + m) para el recorrido completo, espacio O(1). Lanza InvalidOperationException si la tabla se modifica durante el recorrido. |
| `VisualizarCubetas` | Tiempo O(n + m), espacio O(n + min(m, maxCubetas)) del texto. |
: Tabla hash: complejidad por operación (fuente: `src/Logistica.Estructuras/NoLineales/Hash/TablaHash.cs`). {#tbl:cx-tabla-hash}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `constructor` | Tiempo O(1), espacio O(1). |
| `Contar` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `Altura` | Tiempo O(1) (cada nodo guarda su altura), espacio O(1). |
| `indexador [ ]` | Lectura O(log n) iterativa, espacio O(1). Escritura O(log n), espacio O(log n) de recursion. |
| `Agregar` | Tiempo O(log n) garantizado (a lo mas una rotacion simple o doble); espacio O(log n) de recursion. |
| `Obtener` | Tiempo O(log n) garantizado, espacio O(1). |
| `IntentarObtener` | Tiempo O(log n) garantizado, espacio O(1). |
| `Contiene` | Tiempo O(log n) garantizado, espacio O(1). |
| `Eliminar` | Tiempo O(log n) garantizado (puede requerir O(log n) rotaciones); espacio O(log n) de recursion. |
| `Minimo` | Tiempo O(log n), espacio O(1). |
| `Maximo` | Tiempo O(log n), espacio O(1). |
| `RecorridoInorden` | Tiempo O(n), espacio O(n) del arreglo + O(log n) de recursion. |
| `RecorridoPreorden` | Tiempo O(n), espacio O(n) del arreglo + O(log n) de recursion. |
| `RecorridoPostorden` | Tiempo O(n), espacio O(n) del arreglo + O(log n) de recursion. |
| `BuscarRango` | Tiempo O(log n + k), con k = claves devueltas; espacio O(k) + O(log n) de recursion. |
| `Claves` | Tiempo O(n), espacio O(n). |
| `Valores` | Tiempo O(n), espacio O(n) + O(log n) de recursion. |
| `Limpiar` | Tiempo O(1), espacio O(1). |
| `ValidarInvariantes` | Tiempo O(n), espacio O(log n) de recursion. |
| `GetEnumerator` | Tiempo O(n) para el recorrido completo (O(1) amortizado por elemento), espacio O(log n) de la pila. Lanza InvalidOperationException si el arbol se modifica durante el recorrido. |
: Árbol AVL: complejidad por operación (fuente: `src/Logistica.Estructuras/NoLineales/Arboles/ArbolAvl.cs`). {#tbl:cx-arbol-avl}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `constructor` | Tiempo O(1), espacio O(1). |
| `Contar` | Tiempo O(1), espacio O(1). |
| `EstaVacia` | Tiempo O(1), espacio O(1). |
| `Altura` | Tiempo O(n), espacio O(h) de la pila propia (O(n) si el arbol degenero). |
| `indexador [ ]` | Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1). |
| `Agregar` | Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1). |
| `Obtener` | Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1). |
| `IntentarObtener` | Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1). |
| `Contiene` | Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1). |
| `Eliminar` | Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1). |
| `Minimo` | Tiempo O(h), espacio O(1). |
| `Maximo` | Tiempo O(h), espacio O(1). |
| `Claves` | Tiempo O(n), espacio O(n) del arreglo + O(h) de la pila. |
| `Valores` | Tiempo O(n), espacio O(n) del arreglo + O(h) de la pila. |
| `Limpiar` | Tiempo O(1), espacio O(1). |
| `ValidarInvariantes` | Tiempo O(n), espacio O(h). |
| `GetEnumerator` | Tiempo O(n) para el recorrido completo, espacio O(h). Lanza InvalidOperationException si el arbol se modifica durante el recorrido. |
: Árbol binario de búsqueda (línea base): complejidad por operación (fuente: `src/Logistica.Estructuras/NoLineales/Arboles/ArbolBinarioBusqueda.cs`). {#tbl:cx-arbol-binario-de-busqueda-linea-base}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `constructor` | Tiempo O(1), espacio O(1). |
| `CantidadVertices` | Tiempo O(1), espacio O(1). |
| `CantidadAristas` | Tiempo O(1), espacio O(1). |
| `AgregarVertice` | Tiempo O(1) amortizado (arreglo dinamico + tabla hash), espacio O(1) amortizado. |
| `ContieneVertice` | Tiempo O(1) promedio, espacio O(1). |
| `AgregarArista` | Tiempo O(g) (recorre la lista de origen buscando la arista), espacio O(1) (un nodo). |
| `AgregarAristaBidireccional` | Tiempo O(g(a) + g(b)), espacio O(1). Si a == b se agrega un solo bucle. Se valida todo antes de modificar, asi que si falla no queda media calle agregada. |
| `EliminarArista` | Tiempo O(g), espacio O(1). |
| `ExisteArista` | Tiempo O(g), espacio O(1). |
| `ObtenerPeso` | Tiempo O(g), espacio O(1). |
| `Vecinos` | Tiempo O(g), espacio O(g). |
| `Vertices` | Tiempo O(V), espacio O(V). |
| `ExportarMatrizAdyacencia` | Tiempo O(V^2 + E), espacio O(V^2). SOLO para visualizar la red en forma tabular (demostracion y reporte): para V = 10,000 serian 800 MB. Los algoritmos trabajan siempre con la lista de adyacencia. |
: Grafo ponderado (lista de adyacencia): complejidad por operación (fuente: `src/Logistica.Estructuras/NoLineales/Grafos/GrafoPonderado.cs`). {#tbl:cx-grafo-ponderado-lista-de-adyacencia}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Calcular` | Tiempo O((V + E) log V); espacio O(V + E). |
: Dijkstra: complejidad por operación (fuente: `src/Logistica.Estructuras/NoLineales/Grafos/Algoritmos/Dijkstra.cs`). {#tbl:cx-dijkstra}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Buscar` | Tiempo O(n), con n = contar; espacio O(1). |
: Búsqueda secuencial: complejidad por operación (fuente: `src/Logistica.Estructuras/Busqueda/BusquedaSecuencial.cs`). {#tbl:cx-busqueda-secuencial}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Buscar` | Tiempo O(log n), con n = contar; espacio O(1). |
: Búsqueda binaria: complejidad por operación (fuente: `src/Logistica.Estructuras/Busqueda/BusquedaBinaria.cs`). {#tbl:cx-busqueda-binaria}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Ordenar` | Tiempo O(n log n) mejor y promedio, O(n^2) peor; espacio O(log n); no estable. |
: QuickSort: complejidad por operación (fuente: `src/Logistica.Estructuras/Ordenamiento/QuickSort.cs`). {#tbl:cx-quicksort}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Ordenar` | Tiempo O(n log n) en todos los casos; espacio O(n); estable. |
: MergeSort: complejidad por operación (fuente: `src/Logistica.Estructuras/Ordenamiento/MergeSort.cs`). {#tbl:cx-mergesort}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Ordenar` | Tiempo O(n log n) en todos los casos; espacio O(1); no estable. |
: HeapSort: complejidad por operación (fuente: `src/Logistica.Estructuras/Ordenamiento/HeapSort.cs`). {#tbl:cx-heapsort}

| Operación | Complejidad (texto del código) |
|-------------|-----------------------------|
| `Ordenar` | Tiempo O(n^2) peor y promedio, O(n) mejor, con n = fin - inicio + 1; espacio O(1); estable. |
: InsercionSort: complejidad por operación (fuente: `src/Logistica.Estructuras/Ordenamiento/InsercionSort.cs`). {#tbl:cx-insercionsort}

