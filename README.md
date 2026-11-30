# Logistica de Envios

Plataforma de consola en C#/.NET 10 para recibir, despachar por prioridad, cargar y enrutar pedidos de paqueteria, construida sobre estructuras de datos implementadas desde cero.

[![CI](https://github.com/Oscar-Campos-Soria/logistica-envios/actions/workflows/ci.yml/badge.svg)](https://github.com/Oscar-Campos-Soria/logistica-envios/actions/workflows/ci.yml)

## Descripcion del problema

Una empresa de paqueteria recibe pedidos (uno o varios paquetes de un cliente) mas rapido de lo que puede atenderlos.
Necesita:

1. **Recibir** los pedidos en el orden en que llegan, con un buffer de capacidad fija (contrapresion) o sin limite.
2. **Despacharlos por urgencia** (Express antes que Estandar; a igual prioridad, el mas antiguo) y poder **cancelar**
   cualquiera por folio.
3. **Cargarlos** en una flota de vehiculos de distinta capacidad sin exceder el peso y sin que un pedido menos urgente
   adelante a uno mas urgente.
4. **Calcular rutas minimas** sobre una red de almacenes, centros de acopio y domicilios con calles de doble y de un
   solo sentido, y planificar el recorrido de cada vehiculo.
5. **Buscar guias** al instante, listarlas en orden y consultar rangos.
6. **Auditar** cada operacion con deshacer y rehacer y una bitacora inmutable.

La restriccion academica es que **ninguna** de esas funciones puede usar colecciones de .NET (`List<T>`,
`Dictionary<,>`, `PriorityQueue<,>`, `Array.Sort`, LINQ...): cada estructura esta escrita desde cero con nodos enlazados
o arreglos propios, documentada con su complejidad y medida empiricamente contra la teoria. La regla se verifica al
compilar con `Microsoft.CodeAnalysis.BannedApiAnalyzers` (error `RS0030`, ver [BannedSymbols.txt](BannedSymbols.txt)) y
en el CI con un `grep`. Reglas completas del proyecto: [AGENTS.md](AGENTS.md).

## Requisitos

**Software**

| Herramienta | Version | Para que |
|---|---|---|
| .NET SDK | 10.0 (probado con 10.0.400, runtime 10.0.11) | compilar, ejecutar, probar y medir |
| Python 3 + matplotlib | 3.10 o superior / matplotlib 3.x | SOLO para regenerar las graficas y el resumen del banco (`scripts/graficar.py`) |
| Python 3 (sin paquetes extra) | 3.10 o superior | `scripts/metricas_codigo.py`, `scripts/cobertura.py`, `scripts/verificar_readme.py` |

**Hardware minimo**: cualquier equipo x64 o ARM64 que ejecute .NET 10, 2 GB de RAM libres y ~500 MB de disco para el
SDK y la compilacion. El banco completo usa ~150 MB de RAM como maximo (pico medido con `/usr/bin/time` en los escenarios de busqueda y Dijkstra) y tarda ~5 min; el modo
`--rapido` tarda segundos. Las cifras publicadas se midieron en un AMD Ryzen 5 3450U (8 hilos, 5.7 GiB) con Fedora 44.

## Arquitectura

Seis proyectos en capas. Cada flecha es una referencia de proyecto; ninguna capa conoce a las de arriba.

```mermaid
graph TD
    Consola["Logistica.Consola<br/>menus, demo guiada, E/S"] --> Servicios
    Benchmark["Logistica.Benchmark<br/>banco empirico -> CSV"] --> Servicios
    Benchmark --> Dominio
    Benchmark --> Estructuras
    Servicios["Logistica.Servicios<br/>despacho, catalogo, ruteo, carga, auditoria"] --> Dominio
    Servicios --> Estructuras
    Dominio["Logistica.Dominio<br/>Pedido, Paquete, Vehiculo, maquina de estados"] --> Estructuras
    Estructuras["Logistica.Estructuras<br/>TDAs genericos desde cero"]
    Tests["Logistica.Tests<br/>xUnit"] -.-> Consola
    Tests -.-> Benchmark
    Tests -.-> Servicios
    Tests -.-> Dominio
    Tests -.-> Estructuras
```

Arbol de carpetas (2 niveles):

```
logistica-envios/
├── .github/workflows/        ci.yml: compilar, probar con cobertura, grep de colecciones, banco rapido
├── benchmark/
│   ├── graficas/             PNG generados por scripts/graficar.py
│   └── resultados/           CSV del banco, entorno.txt y resumen.md (se versionan)
├── scripts/                  graficar.py, metricas_codigo.py, cobertura.py, verificar_readme.py
├── src/
│   ├── Logistica.Estructuras/  Contratos, Excepciones, Lineales, NoLineales (Hash, Arboles, Grafos), Busqueda, Ordenamiento
│   ├── Logistica.Dominio/      Entidades, Enumeraciones, Excepciones
│   ├── Logistica.Servicios/    Comun, Despacho, Auditoria, Catalogo, Clientes, Ruteo, AsignacionCarga, Lotes, Simulacion
│   ├── Logistica.Consola/      Arranque, Menus, Demo, EntradaSalida
│   └── Logistica.Benchmark/    Infraestructura, Escenarios, LineasBase
├── tests/
│   └── Logistica.Tests/        Estructuras, Dominio, Servicios, Consola, Benchmark
├── AGENTS.md  BannedSymbols.txt  Directory.Build.props  Directory.Build.targets  Logistica.slnx
└── .editorconfig  .gitattributes  .gitignore
```

## Estructuras de datos implementadas

Todas en `src/Logistica.Estructuras/` (rutas relativas a esa carpeta). n = elementos, h = altura, V/E = vertices/aristas.

| Estructura | Archivo | Uso en el sistema | Complejidad |
|---|---|---|---|
| Arreglo dinamico | `Lineales/ArregloDinamico.cs` | bitacora de auditoria, carga de cada vehiculo, resultados | acceso O(1); agregar al final O(1) amortizado; insertar/eliminar en medio O(n) |
| Lista doblemente enlazada | `Lineales/ListaEnlazada.cs` | pedidos despachados pendientes de carga (cola doble) | agregar/quitar en extremos O(1); buscar O(n) |
| Pila enlazada | `Lineales/Pila.cs` | historial de deshacer y de rehacer; recorrido inorden iterativo | apilar/desapilar/cima O(1) |
| Cola circular (arreglo fijo) | `Lineales/ColaCircular.cs` | buffer de recepcion ESTATICO (50, con contrapresion) | encolar/desencolar O(1); espacio O(capacidad) |
| Cola enlazada | `Lineales/ColaEnlazada.cs` | buffer de recepcion DINAMICO (sin limite) | encolar/desencolar O(1) |
| Cola de prioridad (monticulo binario minimo) | `NoLineales/ColaPrioridad.cs` | despacho por urgencia; cola de Dijkstra | encolar/desencolar O(log n); ver frente O(1) |
| Tabla hash (encadenamiento, FNV-1a, rehash x2) | `NoLineales/Hash/TablaHash.cs` | catalogo por guia, pedidos activos, clientes, cache de rutas | buscar/insertar/eliminar O(1) promedio, O(n) peor caso |
| Arbol AVL | `NoLineales/Arboles/ArbolAvl.cs` | catalogo ordenado por guia: listado y rangos | buscar/insertar/eliminar O(log n) garantizado; rango O(log n + k) |
| Arbol binario de busqueda (simple) | `NoLineales/Arboles/ArbolBinarioBusqueda.cs` | linea base del AVL en el banco (degenera con claves ordenadas) | O(h): O(log n) promedio, O(n) peor caso |
| Grafo ponderado dirigido (lista de adyacencia) | `NoLineales/Grafos/GrafoPonderado.cs` | red logistica (18 nodos de ejemplo) | agregar arista O(1); vecinos de u O(grado(u)); espacio O(V + E) |
| Dijkstra (monticulo + eliminacion perezosa) | `NoLineales/Grafos/Algoritmos/Dijkstra.cs` | ruta minima, hoja de ruta con traza, recorrido de vehiculos | O((V + E) log V) tiempo, O(V + E) espacio |
| Busqueda secuencial / binaria | `Busqueda/BusquedaSecuencial.cs`, `Busqueda/BusquedaBinaria.cs` | comparacion contra la tabla hash en el menu y el banco | O(n) / O(log n) |
| QuickSort 3 vias, MergeSort, HeapSort, InsercionSort | `Ordenamiento/QuickSort.cs`, `Ordenamiento/MergeSort.cs`, `Ordenamiento/HeapSort.cs`, `Ordenamiento/InsercionSort.cs` | ordenar lotes de paquetes por criterio | O(n log n) promedio (QuickSort O(n^2) peor), MergeSort estable, HeapSort O(1) extra; Insercion O(n^2) |

Los contratos (`Contratos/IDiccionario.cs`, `IPila.cs`, `ICola.cs`, `IColaPrioridad.cs`, `IGrafo.cs`, `IGrafoLectura.cs`)
y las excepciones propias (`Excepciones/EstructuraDatosException.cs` y derivadas) viven en la misma biblioteca.

## Compilar y ejecutar

```bash
dotnet build Logistica.slnx                                          # 0 advertencias (TreatWarningsAsErrors)
dotnet run --project src/Logistica.Consola                           # menu interactivo (elige buffer estatico o dinamico)
dotnet run --project src/Logistica.Consola -- --demo                 # demostracion guiada, con pausa entre secciones
dotnet run --project src/Logistica.Consola -- --demo --sin-pausa     # demostracion completa sin pausas
dotnet run --project src/Logistica.Consola -- --semilla 7            # otra semilla de datos (menu o demo)
```

La semilla por defecto es `20261129`: con ella la demostracion produce siempre la misma salida.

## Pruebas

```bash
dotnet test Logistica.slnx                                       # 916 pruebas xUnit
dotnet test Logistica.slnx --collect:"XPlat Code Coverage"       # con cobertura (coverlet)
python3 scripts/cobertura.py                                     # resumen por proyecto del ultimo reporte
```

Estado actual: **916 pruebas, 0 fallas**. Cada estructura tiene pruebas de casos de borde (vacia, un elemento,
duplicados, limites de capacidad y redimensionamiento, entradas invalidas), pruebas de contrato compartidas por las tres
implementaciones de `IDiccionario`, pruebas de propiedades contra colecciones de .NET (solo en `tests/`), pruebas de
liberacion de memoria con `WeakReference` y una prueba de estabilidad de 2,000 ciclos de vida de pedidos.

Cobertura (Debug, `scripts/cobertura.py`):

| proyecto | % lineas | % ramas |
|---|---:|---:|
| Logistica.Benchmark | 97.7 % | 91.7 % |
| Logistica.Consola | 93.9 % | 89.0 % |
| Logistica.Dominio | 97.1 % | 97.7 % |
| Logistica.Estructuras | 97.3 % | 97.5 % |
| Logistica.Servicios | 95.6 % | 90.8 % |
| **Total** | **96.4 %** | **94.0 %** |

Lo no cubierto es, sobre todo, `ConsolaSistema` (el adaptador a `System.Console`; las pruebas usan una consola falsa)
y los constructores de excepciones que no se usan con mensaje interno.

## Banco de pruebas (benchmark)

```bash
dotnet run -c Release --project src/Logistica.Benchmark -- --escenario todos    # ~5 min; escribe benchmark/resultados/*.csv
dotnet run -c Release --project src/Logistica.Benchmark -- --rapido             # segundos, tamanos pequenos
python3 scripts/graficar.py                                                     # graficas PNG + resumen.md
```

Siempre en **Release** (en Debug el banco imprime un aviso: el JIT no optimiza). Cada medicion: 1 corrida de
calentamiento (en la que se cuentan las comparaciones), GC completo antes de cada repeticion y mediana de R
repeticiones; el proyecto desactiva la compilacion por niveles (TieredCompilation) para que los tamanos pequenos no se
midan con codigo sin optimizar. Resultados completos, entorno y ajustes teoricos por minimos cuadrados:
[benchmark/resultados/resumen.md](benchmark/resultados/resumen.md).

Cifras de la corrida publicada (`--escenario todos`, semilla 20261129, 309.2 s, AMD Ryzen 5 3450U, .NET 10.0.11,
Release; entorno completo en [benchmark/resultados/entorno.txt](benchmark/resultados/entorno.txt)):

| Medicion (n = 100,000 salvo que se indique) | Resultado | Teoria | Ajuste |
|---|---:|---|---|
| QuickSort 3 vias, `Paquete[]` aleatorio | 27.7 ms; 0.77·n log2 n comparaciones | O(n log n) | c·n log2 n, R^2 = 0.995 |
| MergeSort, `Paquete[]` aleatorio | 45.9 ms; 0.99·n log2 n comparaciones | O(n log n) | R^2 = 0.990 |
| HeapSort, `Paquete[]` aleatorio | 69.9 ms; 1.82·n log2 n comparaciones | O(n log n) | R^2 = 0.981 |
| `Array.Sort` (referencia), `Paquete[]` aleatorio | 28.1 ms | O(n log n) | R^2 = 0.990 |
| InsercionSort, `Paquete[]` aleatorio, n = 50,000 | 10,957.5 ms (100,000 omitido: ~44,153 ms estimado) | O(n^2) | c·n^2, R^2 = 0.9995 |
| QuickSort con muchas claves repetidas (patron "urgencia") | 7.9 ms; 0.15·n log2 n comparaciones | menor que n log n | - |
| Tabla hash, busqueda | 219 ns; 0.9 comparaciones; factor de carga 0.381, cadena maxima 4 | O(1) | - |
| AVL, claves consecutivas | 784 ns; 15.8 comparaciones; altura 17 | O(log n) | - |
| ABB, claves consecutivas, n = 50,000 | 357,442 ns; 27,419.8 comparaciones; altura 50,000 | O(n) degenerado | - |
| Busqueda binaria / secuencial | 686 ns / 598,660 ns | O(log n) / O(n) | - |
| Monticulo: encolar y desencolar n | 25.6 ms | O(n log n) | R^2 = 0.999 |
| Lista ordenada (linea base), n = 50,000 | 5,643.5 ms | O(n^2) | - |
| Dijkstra, V = 50,000, E = 200,000 | 48.0 ms | O((V + E) log V) | c·(V+E) log2 V, R^2 = 0.990 |

**Ordenamiento, datos aleatorios.** QuickSort de 3 vias y MergeSort siguen n log n (R^2 &gt; 0.98) y compiten con
`Array.Sort` (introsort de .NET, solo como referencia); InsercionSort es cuadratico y se omite a partir de 100,000
(se muestra la estimacion c·n^2).

![Tiempo de ordenamiento con datos aleatorios](benchmark/graficas/ordenamiento_tiempo_aleatorio.png)

**Busqueda.** La tabla hash queda casi constante (1 comparacion por busqueda); AVL y busqueda binaria crecen como
log n; la secuencial y el ABB con claves consecutivas, como n.

![Nanosegundos por busqueda](benchmark/graficas/busqueda_ns.png)

**Alturas.** Con claves consecutivas el ABB degenera en una lista (altura = n), mientras el AVL se mantiene por debajo de
1.44 log2 n: es la razon de usar AVL en el catalogo.

![Altura del AVL contra el ABB](benchmark/graficas/busqueda_alturas.png)

## Arbol de menus

Al iniciar se elige el buffer de recepcion: 1 = estatico (`ColaCircular` de 50, con contrapresion) o 2 = dinamico
(`ColaEnlazada` sin limite). Opcion -> funcion -> estructura:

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

## Correspondencia con la rubrica

| Criterio | Donde se cumple |
|---|---|
| Estructuras implementadas desde cero, sin colecciones nativas | `src/Logistica.Estructuras/`; `BannedSymbols.txt` + `Directory.Build.props` (error RS0030); paso de `grep` en `.github/workflows/ci.yml` |
| Seleccion justificada de cada estructura para el problema | tabla "Estructuras de datos implementadas" y seccion "Decisiones tecnicas" de este README; `/// <remarks>` de cada servicio |
| Complejidad temporal y espacial documentada | comentario XML `/// <summary>`/`<remarks>` en cada estructura y operacion publica (`GenerateDocumentationFile` activo) |
| Manejo de errores y casos de borde | `src/Logistica.Estructuras/Excepciones/`, `src/Logistica.Dominio/Excepciones/`; menu 7 "Casos de borde" (`src/Logistica.Consola/Menus/MenuCasosBorde.cs`) |
| Pruebas unitarias con casos de borde | `tests/Logistica.Tests/` (916 pruebas, 96.4 % de lineas); nomenclatura `Metodo_Escenario_ResultadoEsperado` |
| Analisis empirico contra la teoria | `src/Logistica.Benchmark/`, `benchmark/resultados/resumen.md` (ajustes c·f(n) con R^2), `benchmark/graficas/` |
| Gestion de memoria | `tests/Logistica.Tests/Estructuras/LiberacionMemoriaTests.cs`, `tests/Logistica.Tests/Servicios/EstabilidadMemoriaTests.cs` |
| Clean Code y SOLID | `scripts/metricas_codigo.py` (0 metodos &gt; 40 lineas, 0 clases &gt; 400 lineas, 1 tipo publico por archivo); interfaces `IReloj`, `IConsola`, `IBufferRecepcion`, `IFuncionDispersion`, `IGrafoLectura` |
| Interfaz de usuario | menu por modulos (`src/Logistica.Consola/Menus/`), lector de entrada robusto, demostracion guiada (`src/Logistica.Consola/Demo/GuionDemostracion.cs`) |
| Control de versiones e integracion continua | historial de commits convencionales; `.github/workflows/ci.yml`; `.gitattributes` |
| Documentacion | este README, `AGENTS.md`, comentarios XML en espanol |

## Decisiones tecnicas destacadas

- **AVL y no ABB simple para el catalogo.** Las guias se emiten consecutivas (`GUIA-000001`, `GUIA-000002`...). Un ABB
  simple con claves ordenadas degenera en lista: con 50,000 guias su altura fue 50,000 y cada busqueda hizo ~27,000
  comparaciones. Con 100,000 guias consecutivas el AVL tiene altura 17 y hace ~16 comparaciones por busqueda. La tabla hash da la
  busqueda exacta O(1) y el AVL aporta lo que la tabla no puede: listado ordenado y rangos en O(log n + k).
- **QuickSort con particion de 3 vias de Bentley-McIlroy + mediana de tres.** La particion de Dijkstra (un solo barrido)
  hacia ~10.2·n·log n comparaciones con datos ya ordenados; Bentley-McIlroy barre desde ambos extremos y aparta los
  iguales a las orillas, asi que los lotes con muchas claves repetidas (prioridades, pesos redondeados) cuestan menos que
  n log n (0.15 n log n en el patron "urgencia"). La recursion va siempre a la zona menor: pila O(log n) garantizada.
- **Eliminacion perezosa en la cola de prioridad.** Cancelar un pedido no lo saca del monticulo (seria O(n) buscarlo):
  se marca Cancelado y se descarta cuando llega al frente. Dijkstra usa la misma idea: cuando una distancia mejora se
  encola una entrada nueva y la vieja se ignora al salir, lo que evita implementar "disminuir clave".
- **Buffer estatico o dinamico detras de una interfaz.** `IBufferRecepcion` tiene dos implementaciones:
  `ColaCircular` de capacidad fija, que rechaza con `DesbordamientoException` (contrapresion), y `ColaEnlazada` sin
  limite. Se elige al iniciar y el despacho no cambia.
- **Best-fit sin adelantamiento.** Cada pedido, en orden de prioridad, va al vehiculo donde queda MENOS espacio libre
  (deja huecos grandes para los pedidos pesados). Si el pedido del frente no cabe en ningun vehiculo, la asignacion se
  DETIENE en lugar de saltarlo: un pedido menos urgente nunca adelanta a uno mas urgente. Un pedido mas pesado que el
  vehiculo mas grande se cancela con auditoria, porque nunca cabria.
- **Cache de rutas y TieredCompilation.** `ServicioRuteo` guarda un resultado de Dijkstra por origen en una tabla hash
  (a lo mas V entradas) y la vacia si cambia la `Version` de la red; el recorrido de un vehiculo con k paradas ejecuta a
  lo mas k + 2 Dijkstra. En el banco se desactiva la compilacion por niveles del JIT porque, con tamanos pequenos, la
  primera medicion corria con codigo sin optimizar y distorsionaba las curvas.

## Autor

Oscar Campos Soria — Tecnologico Nacional de Mexico (TecNM).
