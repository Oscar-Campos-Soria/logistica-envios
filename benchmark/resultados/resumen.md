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
fecha_inicio: 2026-11-29 21:34:18
duracion_total_s: 296.3
```

## Ordenamiento

Tiempo de CPU (mediana, ms) por tamano. `comp/teo` = comparaciones medidas / teorico en el n mayor medido (teorico n log2 n; insercion: n^2/4 aleatorio, n^2/2 inverso, n - 1 ordenado, n^2/8 urgencia). Los casos omitidos muestran la estimacion extrapolada c*n^2 entre parentesis.

### Paquete[]

| patron | algoritmo | n=10,000 | n=50,000 | n=100,000 | comp/teo |
|---|---|---:|---:|---:|---:|
| aleatorio | QuickSort | 2.060 | 10.299 | 26.418 | 0.772 |
| aleatorio | MergeSort | 3.133 | 17.716 | 44.155 | 0.992 |
| aleatorio | HeapSort | 4.578 | 32.135 | 67.461 | 1.817 |
| aleatorio | InsercionSort | 268.728 | 9,022.129 | omitido (~36,365) | 0.994 |
| aleatorio | Array.Sort | 2.152 | 11.266 | 28.200 | 0.916 |
| ordenado | QuickSort | 0.906 | 8.031 | 21.169 | 0.525 |
| ordenado | MergeSort | 0.295 | 2.899 | 6.024 | 0.060 |
| ordenado | HeapSort | 2.846 | 22.334 | 52.850 | 1.668 |
| ordenado | InsercionSort | 0.200 | 2.631 | 6.216 | 1.000 |
| ordenado | Array.Sort | 0.995 | 8.345 | 22.793 | 0.856 |
| inverso | QuickSort | 1.004 | 8.873 | 23.430 | 0.585 |
| inverso | MergeSort | 1.551 | 12.779 | 34.902 | 0.438 |
| inverso | HeapSort | 2.857 | 23.559 | 58.876 | 1.753 |
| inverso | InsercionSort | 498.477 | 30,803.563 | omitido (~124,076) | 0.997 |
| inverso | Array.Sort | 1.109 | 9.498 | 25.693 | 0.912 |
| urgencia | QuickSort | 0.410 | 3.029 | 7.373 | 0.146 |
| urgencia | MergeSort | 1.452 | 10.199 | 23.783 | 0.634 |
| urgencia | HeapSort | 1.428 | 9.617 | 24.108 | 0.972 |
| urgencia | InsercionSort | 86.090 | 2,690.797 | omitido (~10,875) | 0.836 |
| urgencia | Array.Sort | 1.208 | 8.606 | 19.328 | 0.847 |

### int[]

| patron | algoritmo | n=10,000 | n=50,000 | n=100,000 | comp/teo |
|---|---|---:|---:|---:|---:|
| aleatorio | QuickSort | 1.216 | 7.205 | 15.583 | 1.517 |
| aleatorio | MergeSort | 1.076 | 6.272 | 13.702 | 0.992 |
| aleatorio | HeapSort | 1.572 | 9.505 | 19.925 | 1.818 |
| aleatorio | InsercionSort | 107.685 | 2,696.801 | omitido (~10,827) | 0.999 |
| aleatorio | Array.Sort | 0.951 | 5.666 | 12.132 | 1.138 |
| ordenado | QuickSort | 0.600 | 3.240 | 6.925 | 0.848 |
| ordenado | MergeSort | 0.079 | 0.321 | 0.607 | 0.060 |
| ordenado | HeapSort | 1.451 | 8.401 | 17.796 | 1.874 |
| ordenado | InsercionSort | 0.045 | 0.253 | 0.469 | 1.000 |
| ordenado | Array.Sort | 0.508 | 2.728 | 5.873 | 0.838 |
| inverso | QuickSort | 0.658 | 3.423 | 7.385 | 0.908 |
| inverso | MergeSort | 0.701 | 3.977 | 8.515 | 0.735 |
| inverso | HeapSort | 1.392 | 8.081 | 17.203 | 1.762 |
| inverso | InsercionSort | 219.837 | 5,415.622 | omitido (~21,749) | 1.000 |
| inverso | Array.Sort | 0.789 | 4.843 | 10.605 | 1.502 |
| urgencia | QuickSort | 0.190 | 0.808 | 1.552 | 0.161 |
| urgencia | MergeSort | 0.604 | 3.395 | 6.935 | 0.729 |
| urgencia | HeapSort | 0.785 | 4.260 | 9.018 | 0.929 |
| urgencia | InsercionSort | 54.053 | 1,350.078 | omitido (~5,420) | 1.001 |
| urgencia | Array.Sort | 0.845 | 3.067 | 6.495 | 0.837 |

## Busqueda

ns por busqueda (mediana). `comp/busq` = comparaciones por busqueda en el n mayor medido; teorico por busqueda: 1 (tabla hash), log2 n (AVL, ABB aleatorio, binaria), n/2 (secuencial, ABB degenerado).

| estructura | insercion | n=10,000 | n=50,000 | n=100,000 | comp/busq | teorico | altura | factor de carga | cadena max |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| TablaHash | n/a | 57 | 179 | 209 | 0.9 | 1.0 | - | 0.381 | 4 |
| ArbolAvl | consecutivas | 269 | 567 | 785 | 15.8 | 16.6 | 17 | - | - |
| ArbolBinarioBusqueda | consecutivas | 72,837 | 376,979 | omitido | 27,419.8 | 25,000.0 | 50000 | - | - |
| ArbolAvl | aleatorias | 276 | 564 | 801 | 16.1 | 16.6 | 20 | - | - |
| ArbolBinarioBusqueda | aleatorias | 359 | 705 | 957 | 20.2 | 16.6 | 42 | - | - |
| BusquedaBinaria | n/a | 284 | 473 | 644 | 16.7 | 16.6 | - | - | - |
| BusquedaSecuencial | n/a | 48,906 | 273,035 | 537,792 | 54,702.5 | 50,000.0 | - | - | - |

## Cola de prioridad

Encolar n y desencolar n (CPU, mediana, ms). `comp/teo` en el n mayor medido (teorico n log2 n contra n^2/2).

| estructura | n=10,000 | n=50,000 | n=100,000 | comparaciones | comp/teo |
|---|---:|---:|---:|---:|---:|
| Monticulo | 1.856 | 11.816 | 26.545 | 3,059,533 | 1.842 |
| ListaOrdenada | 108.711 | 5,603.884 | omitido | 625,587,286 | 0.500 |

## Dijkstra

Grafos aleatorios conexos, pesos 1-100. `ns/unidad` = mediana en ns / ((V+E) log2 V): constante si el costo es O((V+E) log V).

| V | E | construccion (ms) | pared mediana (ms) | CPU mediana (ms) | desv (ms) | ns/unidad |
|---:|---:|---:|---:|---:|---:|---:|
| 1,000 | 4,000 | 8.693 | 0.279 | 0.309 | 0.006 | 5.61 |
| 5,000 | 20,000 | 3.608 | 1.767 | 1.780 | 0.058 | 5.75 |
| 10,000 | 40,000 | 7.774 | 5.067 | 5.115 | 0.916 | 7.63 |
| 50,000 | 200,000 | 119.650 | 47.617 | 47.461 | 0.438 | 12.20 |

## Ajustes teoricos (minimos cuadrados, y = c * f(n))

R^2 cercano a 1 = la curva teorica explica los tiempos medidos (CPU). Con 2 o 3 puntos el R^2 es orientativo.

| escenario | serie | modelo | c | R^2 | puntos |
|---|---|---|---:|---:|---:|
| ordenamiento | QuickSort Paquete aleatorio | c*n*log2(n) | 1.542e-05 | 0.9881 | 3 |
| ordenamiento | MergeSort Paquete aleatorio | c*n*log2(n) | 2.587e-05 | 0.9912 | 3 |
| ordenamiento | HeapSort Paquete aleatorio | c*n*log2(n) | 4.068e-05 | 0.9996 | 3 |
| ordenamiento | InsercionSort Paquete aleatorio | c*n^2 | 3.607e-06 | 0.9998 | 2 |
| ordenamiento | Array.Sort Paquete aleatorio | c*n*log2(n) | 1.652e-05 | 0.9908 | 3 |
| ordenamiento | QuickSort int aleatorio | c*n*log2(n) | 9.354e-06 | 0.9999 | 3 |
| ordenamiento | MergeSort int aleatorio | c*n*log2(n) | 8.210e-06 | 0.9997 | 3 |
| ordenamiento | HeapSort int aleatorio | c*n*log2(n) | 1.203e-05 | 0.9999 | 3 |
| ordenamiento | InsercionSort int aleatorio | c*n^2 | 1.079e-06 | 1.0000 | 2 |
| ordenamiento | Array.Sort int aleatorio | c*n*log2(n) | 7.295e-06 | 1.0000 | 3 |
| ordenamiento | QuickSort Paquete ordenado | c*n*log2(n) | 1.227e-05 | 0.9833 | 3 |
| ordenamiento | MergeSort Paquete ordenado | c*n*log2(n) | 3.635e-06 | 0.9976 | 3 |
| ordenamiento | HeapSort Paquete ordenado | c*n*log2(n) | 3.119e-05 | 0.9946 | 3 |
| ordenamiento | InsercionSort Paquete ordenado | c*n | 5.993e-05 | 0.9813 | 3 |
| ordenamiento | Array.Sort Paquete ordenado | c*n*log2(n) | 1.314e-05 | 0.9791 | 3 |
| ordenamiento | QuickSort int ordenado | c*n*log2(n) | 4.168e-06 | 0.9999 | 3 |
| ordenamiento | MergeSort int ordenado | c*n*log2(n) | 3.749e-07 | 0.9864 | 3 |
| ordenamiento | HeapSort int ordenado | c*n*log2(n) | 1.072e-05 | 1.0000 | 3 |
| ordenamiento | InsercionSort int ordenado | c*n | 4.762e-06 | 0.9969 | 3 |
| ordenamiento | Array.Sort int ordenado | c*n*log2(n) | 3.530e-06 | 0.9998 | 3 |
| ordenamiento | QuickSort Paquete inverso | c*n*log2(n) | 1.358e-05 | 0.9831 | 3 |
| ordenamiento | MergeSort Paquete inverso | c*n*log2(n) | 2.013e-05 | 0.9791 | 3 |
| ordenamiento | HeapSort Paquete inverso | c*n*log2(n) | 3.443e-05 | 0.9895 | 3 |
| ordenamiento | InsercionSort Paquete inverso | c*n^2 | 1.231e-05 | 0.9988 | 2 |
| ordenamiento | Array.Sort Paquete inverso | c*n*log2(n) | 1.484e-05 | 0.9802 | 3 |
| ordenamiento | QuickSort int inverso | c*n*log2(n) | 4.438e-06 | 0.9997 | 3 |
| ordenamiento | MergeSort int inverso | c*n*log2(n) | 5.122e-06 | 1.0000 | 3 |
| ordenamiento | HeapSort int inverso | c*n*log2(n) | 1.036e-05 | 1.0000 | 3 |
| ordenamiento | InsercionSort int inverso | c*n^2 | 2.166e-06 | 1.0000 | 2 |
| ordenamiento | Array.Sort int inverso | c*n*log2(n) | 6.350e-06 | 0.9996 | 3 |
| ordenamiento | QuickSort Paquete urgencia | c*n*log2(n) | 4.332e-06 | 0.9926 | 3 |
| ordenamiento | MergeSort Paquete urgencia | c*n*log2(n) | 1.408e-05 | 0.9962 | 3 |
| ordenamiento | HeapSort Paquete urgencia | c*n*log2(n) | 1.410e-05 | 0.9902 | 3 |
| ordenamiento | InsercionSort Paquete urgencia | c*n^2 | 1.076e-06 | 0.9999 | 2 |
| ordenamiento | Array.Sort Paquete urgencia | c*n*log2(n) | 1.151e-05 | 0.9983 | 3 |
| ordenamiento | QuickSort int urgencia | c*n*log2(n) | 9.551e-07 | 0.9902 | 3 |
| ordenamiento | MergeSort int urgencia | c*n*log2(n) | 4.209e-06 | 0.9991 | 3 |
| ordenamiento | HeapSort int urgencia | c*n*log2(n) | 5.437e-06 | 0.9999 | 3 |
| ordenamiento | InsercionSort int urgencia | c*n^2 | 5.400e-07 | 1.0000 | 2 |
| ordenamiento | Array.Sort int urgencia | c*n*log2(n) | 3.927e-06 | 0.9935 | 3 |
| cola_prioridad | Monticulo | c*n*log2(n) | 1.582e-05 | 0.9987 | 3 |
| cola_prioridad | ListaOrdenada | c*n^2 | 2.240e-06 | 0.9991 | 2 |
| dijkstra | Dijkstra+Monticulo | c*(V+E)*log2(V) | 1.200e-05 | 0.9920 | 4 |
