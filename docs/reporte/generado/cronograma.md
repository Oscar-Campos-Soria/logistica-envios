<!-- Generado por scripts/reporte/gantt.py (plan: supuestos/cronograma.json; real: git log). No editar a mano. -->

| Fase | Plan | Real (primer intervalo a último commit) | Commits | Entregable | Depende de |
|------------------|---------|---------------------|-------------|--------------------|-------|
| F1 Viabilidad y reglas tecnicas | 27/11 a 27/11 | 29/11/2026 17:37 a 29/11/2026 17:37 | `75d5ed1` | Solucion que compila con 0 advertencias y analizador activo | — |
| F2 Arquitectura y TDAs | 27/11 a 28/11 | 29/11/2026 17:37 a 29/11/2026 17:52 | `f3e2aae` | Estructuras lineales y monticulo con pruebas | F1 |
| F3 Despacho priorizado y auditoria | 28/11 a 28/11 | 29/11/2026 18:44 a 29/11/2026 19:06 | `dce1797` | Despacho por urgencia y auditoria revertible | F2 |
| F4 Catalogo e indexacion | 28/11 a 29/11 | 29/11/2026 17:52 a 29/11/2026 18:13 | `d38e44f`, `1cd33aa` | Busqueda exacta, listado ordenado y rangos de guias | F2 |
| F5 Red logistica y ruteo | 29/11 a 29/11 | 29/11/2026 18:13 a 30/11/2026 00:07 | `5fbfccf`, `ff15476`, `ad7a8ed` | Rutas minimas, carga de la flota y ciclo de reparto | F2, F3 |
| F6 Ordenamiento masivo y benchmark | 29/11 a 30/11 | 29/11/2026 18:23 a 29/11/2026 22:25 | `eff94a7`, `02ab79d` | CSV del banco y graficas | F2 |
| F7 Pruebas, refactorizacion y cierre | 30/11 a 02/12 | 29/11/2026 19:26 a 30/11/2026 17:03 | `bc842b0`, `10870a0`, `ccf117f`, `8b835b0`, `1ce8045` | Documento tecnico y entrega final | F3, F4, F5, F6 |
| W Version web (W1, W2) | No planeada | 30/11/2026 11:15 a 30/11/2026 12:56 | `dc111d4`, `3a27340` | Version web local animada | F3, F5 |

: Plan contra ejecución real por fase (fechas reales de git log). {#tbl:plan-real}

| Fase | Rol A (responsable: Oscar Uriel Campos Soria) | Rol B (responsable: Oscar Uriel Campos Soria) |
|------|------------------------------------------|------------------------------------------|
| F1 | Contratos de los TDAs | Esqueleto de la solucion, analizador anti-colecciones, Directory.Build.props |
| F2 | Arreglo dinamico, lista doble, pila, colas, monticulo, busquedas | Pruebas de contrato y de propiedad |
| F3 | Clave de prioridad estable | Entidades con maquina de estados, buffers, despacho y auditoria con deshacer/rehacer |
| F4 | Tabla hash FNV-1a, AVL y ABB de comparacion, busquedas | Servicio de catalogo con tres indices |
| F5 | Grafo ponderado y Dijkstra con traza | Red de ejemplo, ruteo con cache, asignacion best-fit y reparto |
| F6 | QuickSort de 3 vias, MergeSort, HeapSort y banco empirico | Graficas y ajuste teorico |
| F7 | Trazas de AVL y hash | Consola, casos de borde, refactorizacion, CI y documento tecnico |
| W | Trazas del monticulo y de Dijkstra para animar | API minima, interfaz HTML/CSS/JS y pruebas de integracion |

: Actividades de los roles A y B por fase (ambos los asumió el mismo alumno). {#tbl:actividades}

| Fase | Horas rol A | Horas rol B | Total |
|---|---:|---:|---:|
| F1 Viabilidad y reglas tecnicas | 2 | 4 | 6 |
| F2 Arquitectura y TDAs | 14 | 4 | 18 |
| F3 Despacho priorizado y auditoria | 4 | 8 | 12 |
| F4 Catalogo e indexacion | 8 | 4 | 12 |
| F5 Red logistica y ruteo | 8 | 8 | 16 |
| F6 Ordenamiento masivo y benchmark | 10 | 4 | 14 |
| F7 Pruebas, refactorizacion y cierre | 4 | 16 | 20 |
| Version web (W1, W2) | 2 | 12 | 14 |
| **Total** | **52** | **60** | **112** |

: Horas estimadas por fase y rol (supuesto de planeación, docs/reporte/supuestos/costo_beneficio.json). {#tbl:horas}
