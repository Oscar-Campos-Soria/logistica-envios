# Resumen del banco de pruebas

Generado por `scripts/graficar.py` a partir de `benchmark/resultados/*.csv`. Tiempos = mediana de R repeticiones (1 calentamiento sin medir, GC completo antes de cada repeticion); las comparaciones se cuentan en la corrida de calentamiento.

## Entorno

```
cpu: AMD Ryzen 5 3450U with Radeon Vega Mobile Gfx
nucleos_logicos: 8
ram: 5.7 GiB
so: Fedora Linux 44 (Forty Four)
dotnet: .NET 10.0.11
gc_servidor: no
configuracion: Release
semilla: 20261129
argumentos: --escenario todos
fecha_inicio: 2026-11-29 23:14:14
duracion_total_s: 309.2
```

## Ordenamiento

Tiempo de CPU (mediana, ms) por tamano. `comp/teo` = comparaciones medidas / teorico en el n mayor medido (teorico n log2 n; insercion: n^2/4 aleatorio, n^2/2 inverso, n - 1 ordenado, n^2/8 urgencia). Los casos omitidos muestran la estimacion extrapolada c*n^2 entre parentesis.

### Paquete[]

| patron | algoritmo | n=10,000 | n=50,000 | n=100,000 | comp/teo |
|---|---|---:|---:|---:|---:|
| aleatorio | QuickSort | 1.883 | 11.623 | 27.701 | 0.772 |
| aleatorio | MergeSort | 2.412 | 18.355 | 45.908 | 0.992 |
| aleatorio | HeapSort | 3.198 | 25.998 | 69.892 | 1.817 |
| aleatorio | InsercionSort | 276.255 | 10,957.521 | omitido (~44,153) | 0.994 |
| aleatorio | Array.Sort | 1.664 | 11.199 | 28.134 | 0.916 |
| ordenado | QuickSort | 0.930 | 8.474 | 24.374 | 0.525 |
| ordenado | MergeSort | 0.185 | 2.855 | 6.106 | 0.060 |
| ordenado | HeapSort | 2.813 | 22.307 | 57.298 | 1.668 |
| ordenado | InsercionSort | 0.164 | 2.722 | 5.972 | 1.000 |
| ordenado | Array.Sort | 1.193 | 9.812 | 22.564 | 0.856 |
| inverso | QuickSort | 1.063 | 9.379 | 25.548 | 0.585 |
| inverso | MergeSort | 1.478 | 16.819 | 36.641 | 0.438 |
| inverso | HeapSort | 2.813 | 24.186 | 61.719 | 1.753 |
| inverso | InsercionSort | 550.329 | 35,183.580 | omitido (~141,690) | 0.997 |
| inverso | Array.Sort | 1.100 | 9.824 | 27.334 | 0.912 |
| urgencia | QuickSort | 0.414 | 2.947 | 7.881 | 0.146 |
| urgencia | MergeSort | 1.382 | 12.243 | 23.565 | 0.634 |
| urgencia | HeapSort | 1.577 | 9.195 | 23.620 | 0.972 |
| urgencia | InsercionSort | 100.350 | 3,287.951 | omitido (~13,270) | 0.836 |
| urgencia | Array.Sort | 1.142 | 8.082 | 18.833 | 0.847 |

### int[]

| patron | algoritmo | n=10,000 | n=50,000 | n=100,000 | comp/teo |
|---|---|---:|---:|---:|---:|
| aleatorio | QuickSort | 1.264 | 7.507 | 16.104 | 1.517 |
| aleatorio | MergeSort | 1.179 | 7.103 | 14.646 | 0.992 |
| aleatorio | HeapSort | 1.507 | 8.918 | 19.177 | 1.818 |
| aleatorio | InsercionSort | 100.146 | 2,528.644 | omitido (~10,154) | 0.999 |
| aleatorio | Array.Sort | 0.926 | 5.492 | 11.863 | 1.138 |
| ordenado | QuickSort | 0.494 | 2.697 | 5.745 | 0.848 |
| ordenado | MergeSort | 0.077 | 0.314 | 0.569 | 0.060 |
| ordenado | HeapSort | 1.352 | 7.935 | 16.881 | 1.874 |
| ordenado | InsercionSort | 0.063 | 0.232 | 0.447 | 1.000 |
| ordenado | Array.Sort | 0.477 | 2.550 | 5.376 | 0.838 |
| inverso | QuickSort | 0.553 | 3.024 | 6.373 | 0.908 |
| inverso | MergeSort | 0.658 | 3.786 | 7.943 | 0.735 |
| inverso | HeapSort | 1.301 | 7.673 | 16.407 | 1.762 |
| inverso | InsercionSort | 202.839 | 5,055.911 | omitido (~20,305) | 1.000 |
| inverso | Array.Sort | 0.739 | 4.499 | 10.604 | 1.502 |
| urgencia | QuickSort | 0.201 | 0.928 | 1.841 | 0.161 |
| urgencia | MergeSort | 0.644 | 3.744 | 7.752 | 0.729 |
| urgencia | HeapSort | 0.722 | 4.069 | 8.600 | 0.929 |
| urgencia | InsercionSort | 50.855 | 1,268.341 | omitido (~5,093) | 1.001 |
| urgencia | Array.Sort | 0.512 | 2.849 | 6.078 | 0.837 |

## Busqueda

ns por busqueda (mediana). `comp/busq` = comparaciones por busqueda en el n mayor medido; teorico por busqueda: 1 (tabla hash), log2 n (AVL, ABB aleatorio, binaria), n/2 (secuencial, ABB degenerado).

| estructura | insercion | n=10,000 | n=50,000 | n=100,000 | comp/busq | teorico | altura | factor de carga | cadena max |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| TablaHash | n/a | 52 | 181 | 219 | 0.9 | 1.0 | - | 0.381 | 4 |
| ArbolAvl | consecutivas | 259 | 604 | 784 | 15.8 | 16.6 | 17 | - | - |
| ArbolBinarioBusqueda | consecutivas | 65,748 | 357,442 | omitido | 27,419.8 | 25,000.0 | 50000 | - | - |
| ArbolAvl | aleatorias | 271 | 657 | 804 | 16.1 | 16.6 | 20 | - | - |
| ArbolBinarioBusqueda | aleatorias | 337 | 693 | 1,001 | 20.2 | 16.6 | 42 | - | - |
| BusquedaBinaria | n/a | 291 | 504 | 686 | 16.7 | 16.6 | - | - | - |
| BusquedaSecuencial | n/a | 50,300 | 265,130 | 598,660 | 54,702.5 | 50,000.0 | - | - | - |

## Cola de prioridad

Encolar n y desencolar n (CPU, mediana, ms). `comp/teo` en el n mayor medido (teorico n log2 n contra n^2/2).

| estructura | n=10,000 | n=50,000 | n=100,000 | comparaciones | comp/teo |
|---|---:|---:|---:|---:|---:|
| Monticulo | 1.857 | 11.510 | 25.632 | 3,059,533 | 1.842 |
| ListaOrdenada | 95.082 | 5,643.495 | omitido | 625,587,286 | 0.500 |

## Dijkstra

Grafos aleatorios conexos, pesos 1-100. `ns/unidad` = mediana en ns / ((V+E) log2 V): constante si el costo es O((V+E) log V).

| V | E | construccion (ms) | pared mediana (ms) | CPU mediana (ms) | desv (ms) | ns/unidad |
|---:|---:|---:|---:|---:|---:|---:|
| 1,000 | 4,000 | 9.243 | 0.274 | 0.291 | 0.006 | 5.50 |
| 5,000 | 20,000 | 3.654 | 1.848 | 1.854 | 0.214 | 6.02 |
| 10,000 | 40,000 | 9.000 | 4.717 | 4.716 | 1.265 | 7.10 |
| 50,000 | 200,000 | 128.304 | 48.048 | 47.805 | 3.958 | 12.31 |

## Ajustes teoricos (minimos cuadrados, y = c * f(n))

R^2 cercano a 1 = la curva teorica explica los tiempos medidos (CPU). Con 2 o 3 puntos el R^2 es orientativo.

| escenario | serie | modelo | c | R^2 | puntos |
|---|---|---|---:|---:|---:|
| ordenamiento | QuickSort Paquete aleatorio | c*n*log2(n) | 1.634e-05 | 0.9951 | 3 |
| ordenamiento | MergeSort Paquete aleatorio | c*n*log2(n) | 2.685e-05 | 0.9899 | 3 |
| ordenamiento | HeapSort Paquete aleatorio | c*n*log2(n) | 4.041e-05 | 0.9812 | 3 |
| ordenamiento | InsercionSort Paquete aleatorio | c*n^2 | 4.380e-06 | 0.9995 | 2 |
| ordenamiento | Array.Sort Paquete aleatorio | c*n*log2(n) | 1.645e-05 | 0.9899 | 3 |
| ordenamiento | QuickSort int aleatorio | c*n*log2(n) | 9.681e-06 | 1.0000 | 3 |
| ordenamiento | MergeSort int aleatorio | c*n*log2(n) | 8.869e-06 | 0.9996 | 3 |
| ordenamiento | HeapSort int aleatorio | c*n*log2(n) | 1.152e-05 | 1.0000 | 3 |
| ordenamiento | InsercionSort int aleatorio | c*n^2 | 1.011e-06 | 1.0000 | 2 |
| ordenamiento | Array.Sort int aleatorio | c*n*log2(n) | 7.122e-06 | 0.9999 | 3 |
| ordenamiento | QuickSort Paquete ordenado | c*n*log2(n) | 1.395e-05 | 0.9716 | 3 |
| ordenamiento | MergeSort Paquete ordenado | c*n*log2(n) | 3.661e-06 | 0.9948 | 3 |
| ordenamiento | HeapSort Paquete ordenado | c*n*log2(n) | 3.336e-05 | 0.9868 | 3 |
| ordenamiento | InsercionSort Paquete ordenado | c*n | 5.833e-05 | 0.9863 | 3 |
| ordenamiento | Array.Sort Paquete ordenado | c*n*log2(n) | 1.338e-05 | 0.9963 | 3 |
| ordenamiento | QuickSort int ordenado | c*n*log2(n) | 3.460e-06 | 0.9999 | 3 |
| ordenamiento | MergeSort int ordenado | c*n*log2(n) | 3.546e-07 | 0.9779 | 3 |
| ordenamiento | HeapSort int ordenado | c*n*log2(n) | 1.016e-05 | 1.0000 | 3 |
| ordenamiento | InsercionSort int ordenado | c*n | 4.518e-06 | 0.9949 | 3 |
| ordenamiento | Array.Sort int ordenado | c*n*log2(n) | 3.244e-06 | 0.9998 | 3 |
| ordenamiento | QuickSort Paquete inverso | c*n*log2(n) | 1.474e-05 | 0.9792 | 3 |
| ordenamiento | MergeSort Paquete inverso | c*n*log2(n) | 2.191e-05 | 0.9965 | 3 |
| ordenamiento | HeapSort Paquete inverso | c*n*log2(n) | 3.597e-05 | 0.9871 | 3 |
| ordenamiento | InsercionSort Paquete inverso | c*n^2 | 1.406e-05 | 0.9988 | 2 |
| ordenamiento | Array.Sort Paquete inverso | c*n*log2(n) | 1.572e-05 | 0.9763 | 3 |
| ordenamiento | QuickSort int inverso | c*n*log2(n) | 3.845e-06 | 0.9999 | 3 |
| ordenamiento | MergeSort int inverso | c*n*log2(n) | 4.795e-06 | 0.9999 | 3 |
| ordenamiento | HeapSort int inverso | c*n*log2(n) | 9.869e-06 | 1.0000 | 3 |
| ordenamiento | InsercionSort int inverso | c*n^2 | 2.022e-06 | 1.0000 | 2 |
| ordenamiento | Array.Sort int inverso | c*n*log2(n) | 6.268e-06 | 0.9960 | 3 |
| ordenamiento | QuickSort Paquete urgencia | c*n*log2(n) | 4.562e-06 | 0.9825 | 3 |
| ordenamiento | MergeSort Paquete urgencia | c*n*log2(n) | 1.444e-05 | 0.9943 | 3 |
| ordenamiento | HeapSort Paquete urgencia | c*n*log2(n) | 1.377e-05 | 0.9879 | 3 |
| ordenamiento | InsercionSort Paquete urgencia | c*n^2 | 1.315e-06 | 0.9998 | 2 |
| ordenamiento | Array.Sort Paquete urgencia | c*n*log2(n) | 1.115e-05 | 0.9962 | 3 |
| ordenamiento | QuickSort int urgencia | c*n*log2(n) | 1.125e-06 | 0.9956 | 3 |
| ordenamiento | MergeSort int urgencia | c*n*log2(n) | 4.691e-06 | 0.9997 | 3 |
| ordenamiento | HeapSort int urgencia | c*n*log2(n) | 5.185e-06 | 0.9999 | 3 |
| ordenamiento | InsercionSort int urgencia | c*n^2 | 5.073e-07 | 1.0000 | 2 |
| ordenamiento | Array.Sort int urgencia | c*n*log2(n) | 3.659e-06 | 1.0000 | 3 |
| cola_prioridad | Monticulo | c*n*log2(n) | 1.530e-05 | 0.9991 | 3 |
| cola_prioridad | ListaOrdenada | c*n^2 | 2.255e-06 | 0.9989 | 2 |
| dijkstra | Dijkstra+Monticulo | c*(V+E)*log2(V) | 1.207e-05 | 0.9904 | 4 |
