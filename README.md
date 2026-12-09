# Logística de Envíos

Plataforma de consola en C#/.NET 10 para recibir, despachar por prioridad, cargar y enrutar pedidos de paquetería, construida sobre estructuras de datos implementadas desde cero.

[![CI](https://github.com/Oscar-Campos-Soria/logistica-envios/actions/workflows/ci.yml/badge.svg)](https://github.com/Oscar-Campos-Soria/logistica-envios/actions/workflows/ci.yml)

## Descripción del problema

Una empresa de paquetería recibe pedidos (uno o varios paquetes de un cliente) más rápido de lo que puede atenderlos.
Necesita:

1. **Recibir** los pedidos en el orden en que llegan, con un buffer de capacidad fija (contrapresión) o sin límite.
2. **Despacharlos por urgencia** (Express antes que Estándar; a igual prioridad, el más antiguo) y poder **cancelar**
   cualquiera por folio.
3. **Cargarlos** en una flota de vehículos de distinta capacidad sin exceder el peso y sin que un pedido menos urgente
   adelante a uno más urgente.
4. **Calcular rutas mínimas** sobre una red de almacenes, centros de acopio y domicilios con calles de doble y de un
   solo sentido, y planificar el recorrido de cada vehículo.
5. **Repartir**: sacar un vehículo a ruta, confirmar cada entrega o registrarla como fallida (el pedido regresa al
   almacén y se reasigna a otro vehículo) y regresar el vehículo a su base.
6. **Buscar guías** al instante, listarlas en orden y consultar rangos.
7. **Auditar** cada operación con deshacer y rehacer y una bitácora inmutable.

La restricción académica es que **ninguna** de esas funciones puede usar colecciones de .NET (`List<T>`,
`Dictionary<,>`, `PriorityQueue<,>`, `Array.Sort`, LINQ...): cada estructura está escrita desde cero con nodos enlazados
o arreglos propios, documentada con su complejidad y medida empíricamente contra la teoría. La regla se verifica al
compilar con `Microsoft.CodeAnalysis.BannedApiAnalyzers` (error `RS0030`, ver [BannedSymbols.txt](BannedSymbols.txt)) y
en el CI con un `grep`. Reglas completas del proyecto: [AGENTS.md](AGENTS.md).

## Requisitos

**Software**

| Herramienta | Versión | Para que |
|---|---|---|
| .NET SDK | 10.0 (probado con 10.0.400, runtime 10.0.11) | compilar, ejecutar, probar y medir |
| Python 3 + matplotlib | 3.10 o superior / matplotlib 3.x | SOLO para regenerar las gráficas y el resumen del banco (`scripts/graficar.py`) |
| Python 3 (sin paquetes extra) | 3.10 o superior | `scripts/metricas_codigo.py`, `scripts/cobertura.py`, `scripts/verificar_readme.py` |

**Hardware mínimo**: cualquier equipo x64 o ARM64 que ejecute .NET 10, 2 GB de RAM libres y ~500 MB de disco para el
SDK y la compilación. El banco completo usa ~150 MB de RAM como máximo (pico medido con `/usr/bin/time` en los escenarios de búsqueda y Dijkstra) y tarda ~5 min; el modo
`--rapido` tarda segundos. Las cifras publicadas se midieron en un AMD Ryzen 5 3450U (8 hilos, 5.7 GiB) con Fedora 44.

## Arquitectura

Siete proyectos en capas. Cada flecha es una referencia de proyecto; ninguna capa conoce a las de arriba.

```mermaid
graph TD
    Consola["Logistica.Consola<br/>menús, demostración guiada, E/S"] --> Servicios
    Web["Logistica.Web<br/>API local + HTML/CSS/JS"] --> Servicios
    Benchmark["Logistica.Benchmark<br/>banco empírico -> CSV"] --> Servicios
    Benchmark --> Dominio
    Benchmark --> Estructuras
    Servicios["Logistica.Servicios<br/>despacho, catálogo, ruteo, carga, reparto, auditoría"] --> Dominio
    Servicios --> Estructuras
    Dominio["Logistica.Dominio<br/>Pedido, Paquete, Vehiculo, máquina de estados"] --> Estructuras
    Estructuras["Logistica.Estructuras<br/>TDAs genéricos desde cero"]
    Tests["Logistica.Tests<br/>xUnit"] -.-> Consola
    Tests -.-> Benchmark
    Tests -.-> Web
    Tests -.-> Servicios
    Tests -.-> Dominio
    Tests -.-> Estructuras
```

Árbol de carpetas (2 niveles):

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
│   ├── Logistica.Servicios/    Comun, Despacho, Auditoria, Catalogo, Clientes, Ruteo, AsignacionCarga, Reparto, Lotes, Simulacion
│   ├── Logistica.Consola/      Arranque, Menus, Demo, EntradaSalida
│   ├── Logistica.Benchmark/    Infraestructura, Escenarios, LineasBase
│   └── Logistica.Web/          Api, Dtos, Red, Sesion, wwwroot
├── tests/
│   └── Logistica.Tests/        Estructuras, Dominio, Servicios, Consola, Benchmark
├── AGENTS.md  BannedSymbols.txt  Directory.Build.props  Directory.Build.targets  Logistica.slnx
└── .editorconfig  .gitattributes  .gitignore
```

## Ciclo de vida del pedido

La máquina de estados es una matriz de adyacencia `bool[7, 7]`
(`src/Logistica.Dominio/Entidades/TransicionesPedido.cs`) con exactamente 10 transiciones; cualquier otra lanza
`TransicionEstadoInvalidaException`. La matriz completa (49 casillas) se prueba en
`tests/Logistica.Tests/Dominio/EntidadesTests.cs` (`TransicionesPedidoTests`).

```mermaid
stateDiagram-v2
    [*] --> Registrado: recibir (buffer FIFO)
    Registrado --> EnColaDespacho: procesar recepción
    Registrado --> Cancelado: cancelar
    EnColaDespacho --> Despachado: despachar (montículo)
    EnColaDespacho --> Cancelado: cancelar
    Despachado --> AsignadoAVehiculo: asignar (best-fit)
    Despachado --> EnColaDespacho: devolver a la cola
    AsignadoAVehiculo --> EnRuta: iniciar ruta
    AsignadoAVehiculo --> Despachado: descargar del vehículo
    EnRuta --> Entregado: confirmar entrega
    EnRuta --> Despachado: entrega fallida (regresa al almacén)
    Entregado --> [*]
    Cancelado --> [*]
```

El vehículo tiene su propio estado (`src/Logistica.Dominio/Enumeraciones/EstadoVehiculo.cs`): en ruta no acepta carga y
la asignación best-fit lo ignora.

```mermaid
stateDiagram-v2
    [*] --> EnBase
    EnBase --> EnRuta: iniciar ruta (con al menos un pedido)
    EnRuta --> EnBase: finalizar ruta (sin pedidos a bordo)
```

Iniciar ruta, confirmar entrega, registrar entrega fallida y finalizar ruta son operaciones del patrón Command
(`src/Logistica.Servicios/Reparto/`): se pueden deshacer y rehacer desde la auditoría. Un ciclo completo
Registrado -&gt; ... -&gt; Entregado se puede deshacer hasta EnColaDespacho; recibir y procesar la recepción son la
entrada del sistema y no se auditan (`CicloCompleto_DeRegistradoAEntregadoYDeshacerHastaDondeLlegaLaAuditoria` en
`tests/Logistica.Tests/Servicios/RepartoTests.cs`).

## Estructuras de datos implementadas

Todas en `src/Logistica.Estructuras/` (rutas relativas a esa carpeta). n = elementos, h = altura, V/E = vertices/aristas.

| Estructura | Archivo | Uso en el sistema | Complejidad |
|---|---|---|---|
| Arreglo dinámico | `Lineales/ArregloDinamico.cs` | bitácora de auditoría, carga de cada vehículo, resultados | acceso O(1); agregar al final O(1) amortizado; insertar/eliminar en medio O(n) |
| Lista doblemente enlazada | `Lineales/ListaEnlazada.cs` | pedidos despachados pendientes de carga (cola doble) | agregar/quitar en extremos O(1); buscar O(n) |
| Pila enlazada | `Lineales/Pila.cs` | historial de deshacer y de rehacer; recorrido inorden iterativo | apilar/desapilar/cima O(1) |
| Cola circular (arreglo fijo) | `Lineales/ColaCircular.cs` | buffer de recepción ESTATICO (50, con contrapresión) | encolar/desencolar O(1); espacio O(capacidad) |
| Cola enlazada | `Lineales/ColaEnlazada.cs` | buffer de recepción DINAMICO (sin límite) | encolar/desencolar O(1) |
| Cola de prioridad (montículo binario mínimo) | `NoLineales/ColaPrioridad.cs` | despacho por urgencia; cola de Dijkstra | encolar/desencolar O(log n); ver frente O(1) |
| Tabla hash (encadenamiento, FNV-1a, rehash x2) | `NoLineales/Hash/TablaHash.cs` | catálogo por guía, pedidos activos, clientes, cache de rutas | buscar/insertar/eliminar O(1) promedio, O(n) peor caso |
| Árbol AVL | `NoLineales/Arboles/ArbolAvl.cs` | catálogo ordenado por guía: listado y rangos | buscar/insertar/eliminar O(log n) garantizado; rango O(log n + k) |
| Árbol binario de búsqueda (simple) | `NoLineales/Arboles/ArbolBinarioBusqueda.cs` | línea base del AVL en el banco (degenera con claves ordenadas) | O(h): O(log n) promedio, O(n) peor caso |
| Grafo ponderado dirigido (lista de adyacencia) | `NoLineales/Grafos/GrafoPonderado.cs` | red logística (18 nodos de ejemplo) | agregar arista O(1); vecinos de u O(grado(u)); espacio O(V + E) |
| Dijkstra (montículo + eliminación perezosa) | `NoLineales/Grafos/Algoritmos/Dijkstra.cs` | ruta mínima, hoja de ruta con traza, recorrido de vehículos | O((V + E) log V) tiempo, O(V + E) espacio |
| Búsqueda secuencial / binaria | `Busqueda/BusquedaSecuencial.cs`, `Busqueda/BusquedaBinaria.cs` | comparación contra la tabla hash en el menú y el banco | O(n) / O(log n) |
| QuickSort 3 vías, MergeSort, HeapSort, InsercionSort | `Ordenamiento/QuickSort.cs`, `Ordenamiento/MergeSort.cs`, `Ordenamiento/HeapSort.cs`, `Ordenamiento/InsercionSort.cs` | ordenar lotes de paquetes por criterio | O(n log n) promedio (QuickSort O(n^2) peor), MergeSort estable, HeapSort O(1) extra; Inserción O(n^2) |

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

La semilla por defecto es `20261129`: con ella la demostración produce siempre la misma salida.

## Versión web

Versión local para la demostración: una API mínima de ASP.NET Core (`src/Logistica.Web/`) y una interfaz en
HTML, CSS y JavaScript puros (`src/Logistica.Web/wwwroot/`), sin npm, frameworks, CDN ni recursos externos: funciona sin
internet. Toda la lógica sigue en C#; el JavaScript solo dibuja en SVG lo que devuelve la API.

```bash
dotnet run --project src/Logistica.Web        # luego abrir la direccion local del puerto 5080 que imprime al arrancar
```

Escucha solo en `localhost:5080` (interfaz de bucle local, sin HTTPS ni autenticación): no se publica en internet. Al
iniciar precarga los datos de la demostración (semilla 20261129): 30 pedidos recibidos y procesados, 3 despachados y el
último deshecho. El botón **Reiniciar datos** los regenera, con buffer estático o dinámico.

| Página | Qué muestra |
|---|---|
| Dashboard | indicadores (pedidos, buffer, cola, pendientes de carga, entregados, entregas fallidas, vehículos en ruta, pilas), flujo de estados con su conteo y ocupación de la flota |
| Pedidos | caja "Buscar guía" con el resultado y dos barras que comparan el tiempo de la tabla hash contra la búsqueda secuencial (una medición tras una llamada de calentamiento); "Nuevo pedido" en un formulario modal (cliente, filas de paquetes con peso de 0.1 a 1000 kg y prioridad, total en vivo; al guardar, aviso con el folio y las guías generadas); tabla con filtros por estado, prioridad y texto (folio, cliente o guía), Ver (panel lateral con paquetes, guías, destino e historial como línea de tiempo) y Cancelar con confirmación |
| Clientes | tabla con Agregar, Editar y Eliminar en ventanas modales; el domicilio se elige de los nodos DOM-xx de la red (DOM-12 con la advertencia "sin acceso por la red"); un cliente con pedidos activos no se puede eliminar |
| Recepción y despacho | el buffer como anillo de 50 casillas con frente y final (estático) o cadena de nodos (dinámico); el montículo como árbol binario y como arreglo alineados, con la traza animada de cada Encolar y Desencolar (comparaciones e intercambios, Reproducir / Pausa / Paso siguiente / Velocidad); botones para generar, procesar, despachar y cancelar; tabla de pedidos |
| Red y rutas | mapa SVG de los 18 nodos (almacenes cuadrados azules, acopios hexágonos verdes, domicilios círculos grises; calles con su km, flecha en las de un solo sentido; DOM-12 punteado). Origen y destino por listas o por clic; Dijkstra animado con el reproductor: nodo extraído relleno, relajaciones que parpadean en verde (mejora) o gris (no), distancia tentativa junto a cada nodo, árbol de predecesores en azul y la ruta mínima final en rojo con su total. Panel sincronizado con el paso: tabla vértice / distancia / predecesor / visitado y la cola de prioridad con las entradas obsoletas tachadas (eliminación perezosa). Debajo, hoja de ruta y matriz de adyacencia plegable; el botón "Probar ruta a DOM-12" muestra el aviso rojo de `CaminoInexistenteException` |
| Flota y reparto | tarjeta por vehículo (barra de capacidad, EN BASE / EN RUTA, pedidos con su estado, Iniciar ruta / Finalizar ruta); "Asignar pendientes" muestra que folio fue a que vehículo y si venía de la cola o de pendientes de carga, los rechazados y el motivo de detención, y resalta las tarjetas que cambiaron. Al elegir un vehículo, el mapa dibuja su recorrido (paradas numeradas, tramos en su color, inalcanzables marcados). En ruta, cada pedido tiene Entregar y Entrega fallida (pide el motivo). "Agregar vehículo" (placa, capacidad y base en un almacén) y "Eliminar" en cada tarjeta, deshabilitado con la explicación si el vehículo está en ruta o con carga |
| Auditoría | pilas de deshacer y rehacer como cartas (cima arriba) con la animación de la carta que cambia de pila, y la bitácora. Todo lo de despacho, flota y reparto se deshace desde aquí |

Los errores de la API llegan como ProblemDetails: 400 si un campo es inválido (con `campo` para mostrar el mensaje bajo
ese campo del formulario), 404 si algo no existe y 409 si choca con una regla de negocio o con el estado de una estructura
(cliente con pedidos activos, vehículo en ruta, cola vacía, buffer lleno, clave duplicada, camino inexistente). La
interfaz valida también en el formulario, pero la fuente de verdad es la API; lo demás se muestra como aviso rojo con la
excepción y la clase que la lanzó. Las altas y bajas de clientes y vehículos no pasan por la auditoría (son catálogos);
cancelar un pedido si, y se deshace desde Auditoría.
Catálogo, Ordenamiento visual y Benchmark (W3) aparecen en la barra como "Próximamente".

La animación de Dijkstra no recalcula nada en JavaScript: `ResultadoDijkstra.Reproducir()` (C#) entrega pasos + 1
estados (distancias, predecesores, visitados y la cola con sus entradas obsoletas) y la página solo los dibuja. Las
coordenadas del mapa son presentación (`src/Logistica.Web/Red/DisposicionRed.cs`): ninguna calle se cruza con otra.

API: `GET /api/red`, `POST /api/rutas/calcular`, `GET /api/flota`, `POST /api/flota/asignar`,
`GET /api/flota/{placa}/recorrido`, `POST /api/flota/{placa}/iniciar-ruta`, `POST /api/flota/{placa}/finalizar-ruta`,
`POST /api/reparto/entregar/{folio}`, `POST /api/reparto/fallida/{folio}`, `GET|POST /api/clientes`,
`GET|PUT|DELETE /api/clientes/{id}`, `GET|POST /api/pedidos` (filtros `?estado=&prioridad=&texto=`), `GET /api/pedidos/{folio}`,
`POST /api/pedidos/{folio}/cancelar`, `GET /api/guias/{guia}`, `POST /api/flota/vehiculos` y
`DELETE /api/flota/vehiculos/{placa}`, además de las de despacho, auditoría y sesión.

Captura de pantalla: pendiente.

## Pruebas

```bash
dotnet test Logistica.slnx                                       # 1087 pruebas xUnit
dotnet test Logistica.slnx --collect:"XPlat Code Coverage"       # con cobertura (coverlet)
python3 scripts/cobertura.py                                     # resumen por proyecto del ultimo reporte
```

Estado actual: **1087 pruebas, 0 fallas**. Cada estructura tiene pruebas de casos de borde (vacía, un elemento,
duplicados, límites de capacidad y redimensionamiento, entradas inválidas), pruebas de contrato compartidas por las tres
implementaciones de `IDiccionario`, pruebas de propiedades contra colecciones de .NET (solo en `tests/`), pruebas de
liberación de memoria con `WeakReference`, una prueba de estabilidad de 2,000 ciclos de vida de pedidos y el ciclo
completo de reparto de punta a punta (`tests/Logistica.Tests/Servicios/RepartoTests.cs`).

Cobertura (Debug, `scripts/cobertura.py`):

| proyecto | % líneas | % ramas |
|---|---:|---:|
| Logistica.Benchmark | 97.7 % | 91.7 % |
| Logistica.Consola | 94.9 % | 90.3 % |
| Logistica.Dominio | 97.3 % | 96.9 % |
| Logistica.Estructuras | 97.8 % | 97.6 % |
| Logistica.Servicios | 96.2 % | 90.6 % |
| Logistica.Web | 97.8 % | 87.5 % |
| **Total** | **96.8 %** | **92.9 %** |

Fuente: `docs/reporte/fuentes/cobertura.txt` (última corrida de `bash scripts/generar_reporte.sh --con-pruebas`).

Lo no cubierto es, sobre todo, `ConsolaSistema` (el adaptador a `System.Console`; las pruebas usan una consola falsa)
y los constructores de excepciones que no se usan con mensaje interno.

## Trazas de algoritmos

Tres trazas paso a paso, visibles en la demostración (`--demo`, secciones 5 y 7) y en los menús 2 y 4:

| Traza | Código | Qué muestra | Pruebas |
|---|---|---|---|
| Dijkstra | `src/Logistica.Estructuras/NoLineales/Grafos/Algoritmos/FormatoTrazaDijkstra.cs` | vértice extraído, distancia y cada relajación (mejora o no); entradas obsoletas descartadas | `tests/Logistica.Tests/Estructuras/Grafos/DijkstraTests.cs` |
| AVL | `src/Logistica.Estructuras/NoLineales/Arboles/TrazaAvl.cs`, `src/Logistica.Estructuras/NoLineales/Arboles/DibujoArbol.cs` | camino de cada inserción, nodo desbalanceado, factor que lo disparo, rotación (II, DD, ID, DI) con su pivote, altura; dibujo final con clave(fb) | `tests/Logistica.Tests/Estructuras/TrazaAvlTests.cs` |
| Tabla hash | `src/Logistica.Estructuras/NoLineales/Hash/TrazaTablaHash.cs` y `TablaHash.VisualizarCubetas` | dispersión FNV-1a en hexadecimal, índice = dispersión &amp; (m - 1), colisión y longitud de cadena, rehash de m a 2m con el n/m que lo provocó; cadenas de cada cubeta | `tests/Logistica.Tests/Estructuras/TrazaTablaHashTests.cs` |

Ejemplo (demo, sección 5): las claves 10, 20, 30, 40, 50, 25 provocan una DD al insertar 30 (en 10, pivote 20), otra DD
al insertar 50 (en 30, pivote 40) y una DI al insertar 25 (en 20, pivote 30):

```
Paso | Clave | Camino         | Rotacion         | Pivote | Altura
-----+-------+----------------+------------------+--------+-------
   3 | 30    | 10 -> 20       | DD en 10 (fb -2) | 20     |      2
   5 | 50    | 20 -> 30 -> 40 | DD en 30 (fb -2) | 40     |      3
   6 | 25    | 20 -> 40 -> 30 | DI en 20 (fb -2) | 30     |      3

                      30(0)
                 /         \
        20(0)               40(-1)
      /      \                    \
 10(0)         25(0)                50(0)
```

En la tabla hash, `GUIA-000001` a `GUIA-000012` en 8 cubetas: `GUIA-000007` dispara el rehash 8 -&gt; 16
(n/m = 7/8 = 0.875 &gt; 0.75) y `GUIA-000010` y `GUIA-000011` colisionan en las cubetas 3 y 10.

**Costo cero sin traza.** El AVL avisa de cada rotación a un `IRegistroRotaciones` opcional
(`registro?.Registrar(...)`, sin eventos de C#); con `null` no se evalúan los argumentos ni se crea ningún objeto.
`Agregar_SinTraza_LasRotacionesNoAsignanMemoria` mide con `GC.GetAllocatedBytesForCurrentThread` que insertar con
cientos de rotaciones asigna lo mismo que sin ninguna, y en Release exactamente un nodo por inserción.

## Banco de pruebas (benchmark)

```bash
dotnet run -c Release --project src/Logistica.Benchmark -- --escenario todos    # ~5 min; escribe benchmark/resultados/*.csv
dotnet run -c Release --project src/Logistica.Benchmark -- --rapido             # segundos, tamanos pequenos
python3 scripts/graficar.py                                                     # graficas PNG + resumen.md
```

Siempre en **Release** (en Debug el banco imprime un aviso: el JIT no optimiza). Cada medición: 1 corrida de
calentamiento (en la que se cuentan las comparaciones), GC completo antes de cada repetición y mediana de R
repeticiones; el proyecto desactiva la compilación por niveles (TieredCompilation) para que los tamaños pequeños no se
midan con código sin optimizar. Resultados completos, entorno y ajustes teóricos por mínimos cuadrados:
[benchmark/resultados/resumen.md](benchmark/resultados/resumen.md).

Cifras de la corrida publicada (`--escenario todos`, semilla 20261129, 309.2 s, AMD Ryzen 5 3450U, .NET 10.0.11,
Release; entorno completo en [benchmark/resultados/entorno.txt](benchmark/resultados/entorno.txt)):

| Medición (n = 100,000 salvo que se indique) | Resultado | Teoría | Ajuste |
|---|---:|---|---|
| QuickSort 3 vías, `Paquete[]` aleatorio | 27.7 ms; 0.77·n log2 n comparaciones | O(n log n) | c·n log2 n, R^2 = 0.995 |
| MergeSort, `Paquete[]` aleatorio | 45.9 ms; 0.99·n log2 n comparaciones | O(n log n) | R^2 = 0.990 |
| HeapSort, `Paquete[]` aleatorio | 69.9 ms; 1.82·n log2 n comparaciones | O(n log n) | R^2 = 0.981 |
| `Array.Sort` (referencia), `Paquete[]` aleatorio | 28.1 ms | O(n log n) | R^2 = 0.990 |
| InsercionSort, `Paquete[]` aleatorio, n = 50,000 | 10,957.5 ms (100,000 omitido: ~44,153 ms estimado) | O(n^2) | c·n^2, R^2 = 0.9995 |
| QuickSort con muchas claves repetidas (patrón "urgencia") | 7.9 ms; 0.15·n log2 n comparaciones | menor que n log n | - |
| Tabla hash, búsqueda | 219 ns; 0.9 comparaciones; factor de carga 0.381, cadena máxima 4 | O(1) | - |
| AVL, claves consecutivas | 784 ns; 15.8 comparaciones; altura 17 | O(log n) | - |
| ABB, claves consecutivas, n = 50,000 | 357,442 ns; 27,419.8 comparaciones; altura 50,000 | O(n) degenerado | - |
| Búsqueda binaria / secuencial | 686 ns / 598,660 ns | O(log n) / O(n) | - |
| Montículo: encolar y desencolar n | 25.6 ms | O(n log n) | R^2 = 0.999 |
| Lista ordenada (línea base), n = 50,000 | 5,643.5 ms | O(n^2) | - |
| Dijkstra, V = 50,000, E = 200,000 | 48.0 ms | O((V + E) log V) | c·(V+E) log2 V, R^2 = 0.990 |

**Ordenamiento, datos aleatorios.** QuickSort de 3 vías y MergeSort siguen n log n (R^2 &gt; 0.98) y compiten con
`Array.Sort` (introsort de .NET, solo como referencia); InsercionSort es cuadrático y se omite a partir de 100,000
(se muestra la estimación c·n^2).

![Tiempo de ordenamiento con datos aleatorios](benchmark/graficas/ordenamiento_tiempo_aleatorio.png)

**Búsqueda.** La tabla hash queda casi constante (1 comparación por búsqueda); AVL y búsqueda binaria crecen como
log n; la secuencial y el ABB con claves consecutivas, como n.

![Nanosegundos por búsqueda](benchmark/graficas/busqueda_ns.png)

**Alturas.** Con claves consecutivas el ABB degenera en una lista (altura = n), mientras el AVL se mantiene por debajo de
1.44 log2 n: es la razón de usar AVL en el catálogo.

![Altura del AVL contra el ABB](benchmark/graficas/busqueda_alturas.png)

## Árbol de menús

Al iniciar se elige el buffer de recepción: 1 = estático (`ColaCircular` de 50, con contrapresión) o 2 = dinámico
(`ColaEnlazada` sin límite). Opción -> función -> estructura:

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
│   ├── 4 Metricas ........................... factor de carga, cubetas, cadena maxima, altura del AVL
│   ├── 5 Traza de insercion en el AVL ....... rotaciones II/DD/ID/DI con pivote + dibujo del arbol (hasta 15 claves)
│   └── 6 Ver cubetas de la tabla hash ....... traza FNV-1a: indice, colisiones, rehash 8 -> 16 y vista de cubetas
├── 3 Flota, carga y reparto
│   ├── 1 Ver flota .......................... barras de ocupacion [#####-----] y marca [EN RUTA]
│   ├── 2 Asignar pedidos pendientes ......... best-fit en orden de prioridad, ignora vehiculos en ruta (deshacible)
│   ├── 3 Ver la carga de un vehiculo
│   ├── 4 Iniciar ruta ....................... pedidos -> EnRuta + recorrido (vecino mas cercano sobre Dijkstra) (deshacible)
│   ├── 5 Confirmar entrega .................. EnRuta -> Entregado, se descarga (deshacible)
│   ├── 6 Registrar entrega fallida .......... EnRuta -> Despachado, al FRENTE de la ListaEnlazada de pendientes (deshacible)
│   └── 7 Finalizar ruta ..................... vehiculo vacio -> EnBase (deshacible)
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
│   ├── 7 Entregar un pedido que no esta EnRuta  ReglaDeNegocioException (matriz de estados)
│   ├── 8 Cargar un vehiculo EnRuta .......... ReglaDeNegocioException (EstadoVehiculo)
│   └── 9 Ejecutar todos
└── 0 Salir
```

## Correspondencia con la rúbrica

Rúbrica de Estructura de Datos (criterios aplicables al proyecto).

| Criterio | Pts | Dónde se cumple |
|---|---:|---|
| 1. Estructuras lineales y no lineales desde cero; memoria dinámica sin fugas ni desbordamientos | 30 | Colas de prioridad: `src/Logistica.Estructuras/NoLineales/ColaPrioridad.cs` (`tests/Logistica.Tests/Estructuras/ColaPrioridadTests.cs`). Pilas: `src/Logistica.Estructuras/Lineales/Pila.cs` (`tests/Logistica.Tests/Estructuras/PilaTests.cs`). Árboles y hash: `src/Logistica.Estructuras/NoLineales/Arboles/ArbolAvl.cs`, `src/Logistica.Estructuras/NoLineales/Hash/TablaHash.cs` (`tests/Logistica.Tests/Estructuras/ArbolAvlTests.cs`, `tests/Logistica.Tests/Estructuras/TablaHashTests.cs`, `tests/Logistica.Tests/Estructuras/DiccionarioContratoTests.cs`). Grafo ponderado: `src/Logistica.Estructuras/NoLineales/Grafos/GrafoPonderado.cs` (`tests/Logistica.Tests/Estructuras/Grafos/GrafoPonderadoTests.cs`). Sin colecciones nativas: `BannedSymbols.txt` (error RS0030) y el `grep` del CI. Sin fugas: `tests/Logistica.Tests/Estructuras/LiberacionMemoriaTests.cs` (WeakReference por estructura) y `tests/Logistica.Tests/Servicios/EstabilidadMemoriaTests.cs` (2,000 ciclos: residual de unos pocos bytes por ciclo; pedidos cancelados y entregados no retenidos). Sin desbordamientos: `DesbordamientoException` en `ColaCircular` y `Pila` con capacidad (`Encolar_ColaLlena_LanzaDesbordamientoYNoModifica`, `Apilar_SuperandoCapacidadMaxima_LanzaDesbordamientoYNoModifica`) y QuickSort con pila O(log n) garantizada (`Ordenar_MillonYaOrdenado_SinDesbordarLaPilaYProfundidadLogaritmica`) |
| 2. Ruteo, búsqueda y ordenamiento: Dijkstra preciso; búsqueda O(log n) u O(1); ordenamiento O(n log n) funcional y eficiente | 25 | Dijkstra: `src/Logistica.Estructuras/NoLineales/Grafos/Algoritmos/Dijkstra.cs`, verificado contra el grafo del Cormen (`Calcular_GrafoDeCormen_DistanciasConocidas`, `Traza_GrafoDeCormen_OrdenDeExtraccionSYZTX`) y en la red de ejemplo (`tests/Logistica.Tests/Servicios/RuteoTests.cs`). Búsqueda O(1): `TablaHash`; O(log n): `ArbolAvl` y `src/Logistica.Estructuras/Busqueda/BusquedaBinaria.cs` (`Binaria_NumeroDeComparaciones_EsLogaritmico` en `tests/Logistica.Tests/Estructuras/BusquedaTests.cs`). Ordenamiento O(n log n): `src/Logistica.Estructuras/Ordenamiento/QuickSort.cs`, `src/Logistica.Estructuras/Ordenamiento/MergeSort.cs`, `src/Logistica.Estructuras/Ordenamiento/HeapSort.cs` (`tests/Logistica.Tests/Estructuras/Ordenamiento/OrdenamientoContratoTests.cs`, `tests/Logistica.Tests/Estructuras/Ordenamiento/EficienciaOrdenamientoTests.cs`); QuickSort a la par de `Array.Sort` (27.7 contra 28.1 ms con 100,000 paquetes) |
| 3. Eficiencia y banco de pruebas empírico: 10,000 a 100,000 registros; complejidad teórica con rigor; gráficas comparativas de CPU | 20 | Banco: `src/Logistica.Benchmark/` con n = 10,000, 50,000 y 100,000 (Dijkstra hasta V = 50,000); tiempo de CPU del proceso, comparaciones contadas y ajuste c·f(n) por mínimos cuadrados con R^2 en `benchmark/resultados/resumen.md`. Complejidad temporal y espacial en el comentario XML de cada estructura y operación, y en la tabla "Estructuras de datos implementadas". Gráficas en `benchmark/graficas/` (`scripts/graficar.py`), incluidas las de este README. Pruebas del banco: `tests/Logistica.Tests/Benchmark/BenchmarkTests.cs` |
| 4. Calidad del código y arquitectura POO: Clean Code, modular, encapsulado, documentado, TDAs; excepciones robustas | 15 | 7 proyectos en capas (diagrama de "Arquitectura"); TDAs como contratos en `src/Logistica.Estructuras/Contratos/`; estado privado y copias defensivas. `scripts/metricas_codigo.py`: 0 métodos de más de 40 líneas, 0 clases de más de 400, 1 tipo público por archivo. SOLID: `IBufferRecepcion`, `IFuncionDispersion`, `IGrafoLectura`, `IReloj`, `IConsola`. Excepciones propias en `src/Logistica.Estructuras/Excepciones/` y `src/Logistica.Dominio/Excepciones/`, probadas en `tests/Logistica.Tests/Estructuras/ExcepcionesTests.cs` y en el menú de casos de borde (`src/Logistica.Consola/Menus/MenuCasosBorde.cs`). Build con 0 advertencias (`TreatWarningsAsErrors`) y CI en `.github/workflows/ci.yml` |

Fases del proyecto integrador:

| Fase | Módulo | Commit |
|---|---|---|
| 1. Viabilidad | solución, contratos de estructuras, analizador anti-colecciones, `AGENTS.md` | `75d5ed1` |
| 2. Arquitectura y TDAs | `src/Logistica.Estructuras/` (lineales, montículo, hash, AVL/ABB, búsquedas, grafo) | `f3e2aae`, `d38e44f`, `1cd33aa`, `5fbfccf` |
| 3. Despacho priorizado y auditoría | `src/Logistica.Dominio/`, `src/Logistica.Servicios/Despacho/`, `src/Logistica.Servicios/Auditoria/` | `dce1797` |
| 4. Catálogo e indexación | `src/Logistica.Servicios/Catalogo/` (tabla hash + AVL) | `ff15476` |
| 5. Red logística y ruteo | `src/Logistica.Servicios/Ruteo/`, `src/Logistica.Servicios/AsignacionCarga/`, `src/Logistica.Servicios/Reparto/` | `5fbfccf` (Dijkstra), `ff15476`; reparto en `ad7a8ed` |
| 6. Ordenamiento masivo y benchmark | `src/Logistica.Estructuras/Ordenamiento/`, `src/Logistica.Servicios/Lotes/`, `src/Logistica.Benchmark/` | `eff94a7`, `02ab79d` |
| 7. Pruebas, refactorización y cierre | `tests/Logistica.Tests/`, `src/Logistica.Consola/` (menús y demo), `scripts/`, CI | `bc842b0`, `10870a0`, `ccf117f`, `8b835b0`, `1ce8045`, `99103e0` |
| Extra. Versión web (W1, W2, W3) | `src/Logistica.Web/` (API mínima y `wwwroot`) | `dc111d4`, `3a27340` |

## Decisiones técnicas destacadas

- **AVL y no ABB simple para el catálogo.** Las guías se emiten consecutivas (`GUIA-000001`, `GUIA-000002`...). Un ABB
  simple con claves ordenadas degenera en lista: con 50,000 guías su altura fue 50,000 y cada búsqueda hizo ~27,000
  comparaciones. Con 100,000 guías consecutivas el AVL tiene altura 17 y hace ~16 comparaciones por búsqueda. La tabla hash da la
  búsqueda exacta O(1) y el AVL aporta lo que la tabla no puede: listado ordenado y rangos en O(log n + k).
- **QuickSort con partición de 3 vías de Bentley-McIlroy + mediana de tres.** La partición de Dijkstra (un solo barrido)
  hacia ~10.2·n·log n comparaciones con datos ya ordenados; Bentley-McIlroy barre desde ambos extremos y aparta los
  iguales a las orillas, así que los lotes con muchas claves repetidas (prioridades, pesos redondeados) cuestan menos que
  n log n (0.15 n log n en el patrón "urgencia"). La recursión va siempre a la zona menor: pila O(log n) garantizada.
- **Eliminación perezosa en la cola de prioridad.** Cancelar un pedido no lo saca del montículo (sería O(n) buscarlo):
  se marca Cancelado y se descarta cuando llega al frente. Dijkstra usa la misma idea: cuando una distancia mejora se
  encola una entrada nueva y la vieja se ignora al salir, lo que evita implementar "disminuir clave".
- **Buffer estático o dinámico detrás de una interfaz.** `IBufferRecepcion` tiene dos implementaciones:
  `ColaCircular` de capacidad fija, que rechaza con `DesbordamientoException` (contrapresión), y `ColaEnlazada` sin
  límite. Se elige al iniciar y el despacho no cambia.
- **Best-fit sin adelantamiento.** Cada pedido, en orden de prioridad, va al vehículo donde queda MENOS espacio libre
  (deja huecos grandes para los pedidos pesados). Si el pedido del frente no cabe en ningún vehículo, la asignación se
  DETIENE en lugar de saltarlo: un pedido menos urgente nunca adelanta a uno más urgente. Un pedido más pesado que el
  vehículo más grande se cancela con auditoría, porque nunca cabría.
- **Cache de rutas y TieredCompilation.** `ServicioRuteo` guarda un resultado de Dijkstra por origen en una tabla hash
  (a lo más V entradas) y la vacía si cambia la `Version` de la red; el recorrido de un vehículo con k paradas ejecuta a
  lo más k + 2 Dijkstra. En el banco se desactiva la compilación por niveles del JIT porque, con tamaños pequeños, la
  primera medición corría con código sin optimizar y distorsionaba las curvas.

## Autor

**Oscar Uriel Campos Soria**, matrícula **I22050324**. Instituto Tecnológico Superior de Monclova (TecNM campus
Monclova), carrera de Informática. Proyecto Integrador de Estructura de Datos (AED-1026) e Ingeniería de Software
(IFE-1015); profesor: Rubén Miguel Riojas Rodríguez.

La guía contempla equipos de dos integrantes; este proyecto se desarrolló de forma individual y el alumno asumió las responsabilidades de los roles A y B.
