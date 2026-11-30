# Logistica de Envios

## Descripcion

Plataforma de consola en C#/.NET 10 para administrar envios, almacen/inventario, despacho priorizado
de pedidos y calculo de rutas optimas de distribucion. Proyecto escolar (TecNM) de Estructura de Datos
e Ingenieria de Software.

Requisito central: **todas las estructuras de datos se implementan desde cero** (nodos enlazados y
arreglos propios). En la logica de estructuras y servicios esta prohibido usar colecciones nativas
de .NET (`List<T>`, `Dictionary<,>`, `PriorityQueue<,>`, LINQ, `Array.Sort`, etc.). La regla se
verifica en compilacion con `Microsoft.CodeAnalysis.BannedApiAnalyzers` (error `RS0030`).
Ver [AGENTS.md](AGENTS.md).

## Requerimientos

- .NET SDK 10.0.400 o superior (`net10.0`).
- Probado en Fedora 44 con VS Code.
- Requerimientos funcionales detallados: Pendiente.

## Arquitectura

```
logistica-envios/
├── Logistica.slnx
├── Directory.Build.props          # Nullable, TreatWarningsAsErrors, docs XML, analizador
├── Directory.Build.targets        # Quita el using implicito de System.Linq donde aplica el analizador
├── BannedSymbols.txt              # Simbolos prohibidos (RS0030) para todo src/ excepto Benchmark
├── .editorconfig
├── AGENTS.md                      # Reglas permanentes
├── benchmark/
│   └── resultados/                # CSV exportados por el benchmark (se versionan)
├── src/
│   ├── Logistica.Estructuras/     # TDAs genericos desde cero
│   │   ├── Contratos/             # IColaPrioridad, IPila, ICola, IDiccionario, IGrafo
│   │   ├── Excepciones/           # EstructuraDatosException y derivadas
│   │   ├── Lineales/              # ArregloDinamico, ListaEnlazada (+NodoLista), Pila, ColaCircular, ColaEnlazada
│   │   ├── NoLineales/            # ColaPrioridad (monticulo binario minimo)
│   │   │   ├── Hash/              # TablaHash (encadenamiento separado), FNV-1a, DispersionGenerica (fmix32)
│   │   │   ├── Arboles/           # ArbolAvl (autobalanceado), ArbolBinarioBusqueda (simple, linea base)
│   │   │   └── Grafos/            # GrafoPonderado (lista de adyacencia)
│   │   │       └── Algoritmos/    # Dijkstra, ResultadoDijkstra (camino recursivo, hoja de ruta, traza)
│   │   ├── Busqueda/              # BusquedaSecuencial, BusquedaBinaria (iterativa)
│   │   └── Ordenamiento/          # QuickSort (3 vias), MergeSort (estable), HeapSort, InsercionSort, comparadores
│   ├── Logistica.Dominio/         # Paquete, Cliente, Pedido, NodoDistribucion, ConexionVial, Vehiculo
│   │   ├── Entidades/             # Cliente, Paquete, Pedido, TransicionesPedido, Vehiculo, ClavePrioridadDespacho...
│   │   ├── Enumeraciones/         # Prioridad, EstadoPedido, TipoNodo
│   │   └── Excepciones/           # DominioException, ReglaDeNegocio, TransicionEstadoInvalida
│   ├── Logistica.Servicios/       # Logica de negocio
│   │   ├── Comun/                 # IReloj, RelojSistema
│   │   ├── Despacho/              # Buffers de recepcion (estatico/dinamico) + despacho priorizado + cancelacion
│   │   ├── Auditoria/             # Command + deshacer/rehacer (dos Pilas) + bitacora
│   │   ├── Catalogo/              # Catalogo de guias: TablaHash + ArbolAvl + arreglo de registro sincronizados
│   │   ├── Ruteo/                 # RedLogistica, RedEjemplo, ServicioRuteo (Dijkstra con cache, vecino mas cercano)
│   │   ├── AsignacionCarga/       # Best-fit en orden de prioridad, revertible por la auditoria
│   │   └── Lotes/                 # Ordenamiento de lotes de paquetes por criterio y algoritmo
│   ├── Logistica.Consola/         # Menu interactivo
│   │   └── Menus/
│   └── Logistica.Benchmark/       # Banco de pruebas -> CSV
│       └── Escenarios/
└── tests/
    └── Logistica.Tests/           # xUnit
```

Dependencias entre proyectos:

| Proyecto    | Referencia a                  |
|-------------|-------------------------------|
| Dominio     | Estructuras                   |
| Servicios   | Dominio, Estructuras          |
| Consola     | Servicios                     |
| Benchmark   | Estructuras, Dominio          |
| Tests       | Todos los proyectos de `src/` |

Decisiones de diseno y diagramas: Pendiente.

## Compilacion y ejecucion

```bash
dotnet build Logistica.slnx
dotnet run --project src/Logistica.Consola
```

```bash
dotnet run --project src/Logistica.Consola -- --demo               # demostracion guiada (pausa entre secciones)
dotnet run --project src/Logistica.Consola -- --demo --sin-pausa   # demostracion sin pausas
dotnet run --project src/Logistica.Consola -- --semilla 7          # otra semilla de datos (menu o demo)
```

Al iniciar el menu se elige el buffer de recepcion: 1 = estatico (ColaCircular de 50, con contrapresion) o
2 = dinamico (ColaEnlazada sin limite). Arbol de menus (opcion -> funcion -> estructura):

```
Menu principal
├── 1 Recepcion y despacho
│   ├── 1 Registrar pedido manual ............ catalogo (TablaHash + AVL) + buffer FIFO
│   ├── 2 Generar N pedidos aleatorios ....... GeneradorDatos (semilla) + buffer FIFO
│   ├── 3 Procesar recepcion ................. buffer -> ColaPrioridad (monticulo binario)
│   ├── 4 Ver siguiente a despachar .......... raiz del monticulo
│   ├── 5 Despachar siguiente ................ ColaPrioridad + Pila de auditoria (deshacible)
│   ├── 6 Cancelar pedido por folio .......... TablaHash de activos + Pila de auditoria
│   └── 7 Ver estado del despacho
├── 2 Catalogo de guias (almacen)
│   ├── 1 Buscar guia ........................ TablaHash O(1) vs busqueda secuencial O(n), con tiempos
│   ├── 2 Listar ordenado (de 20 en 20) ...... recorrido inorden del AVL
│   ├── 3 Buscar rango de guias .............. AVL O(log n + k)
│   └── 4 Metricas ........................... factor de carga, cubetas, cadena maxima, altura del AVL
├── 3 Flota y carga
│   ├── 1 Ver flota .......................... barras de ocupacion [#####-----]
│   ├── 2 Asignar pedidos pendientes ......... best-fit en orden de prioridad (deshacible)
│   └── 3 Ver la carga de un vehiculo
├── 4 Red y rutas
│   ├── 1 Mostrar los nodos .................. GrafoPonderado (lista de adyacencia)
│   ├── 2 Matriz de adyacencia ............... nodos que no son domicilio
│   ├── 3 Calcular ruta minima ............... Dijkstra (traza opcional) + reconstruccion recursiva
│   └── 4 Recorrido de un vehiculo ........... vecino mas cercano sobre Dijkstra con cache
├── 5 Ordenar lote de paquetes
│   └── 1 Generar y ordenar un lote .......... QuickSort / MergeSort / HeapSort, criterio, asc/desc
├── 6 Auditoria (deshacer / rehacer)
│   ├── 1 Deshacer ........................... Pila de deshacer
│   ├── 2 Rehacer ............................ Pila de rehacer
│   ├── 3 Ver la bitacora (ultimos 30) ....... ArregloDinamico que solo crece
│   └── 4 Ver la pila de deshacer ............ de la cima al fondo
├── 7 Casos de borde
│   ├── 1 Ruta hacia DOM-12 .................. CaminoInexistenteException (grafo no conexo)
│   ├── 2 Deshacer con la pila vacia ......... EstructuraVaciaException (Pila)
│   ├── 3 Despachar con la cola vacia ........ EstructuraVaciaException (monticulo)
│   ├── 4 Desbordar el buffer estatico ....... DesbordamientoException (ColaCircular)
│   ├── 5 Guia inexistente ................... ClaveNoEncontradaException (TablaHash)
│   ├── 6 Pedido mas pesado que la flota ..... ReglaDeNegocioException + rechazo automatico
│   └── 7 Ejecutar todos
└── 0 Salir
```

## Pruebas

```bash
dotnet test Logistica.slnx
```

Cobertura y listado de casos por estructura: Pendiente.

## Benchmark

```bash
dotnet run --project src/Logistica.Benchmark -c Release
```

Escenarios, formato del CSV y analisis de resultados: Pendiente.

## Autor

Oscar Campos Soria
