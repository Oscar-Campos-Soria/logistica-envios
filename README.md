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

Uso del menu: Pendiente.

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
