<!-- Generado por scripts/reporte/gantt.py (plan: supuestos/cronograma.json; real: git log). No editar a mano. -->

| Fase | Depende de | Duración (h) | ES | EF | LS | LF | Holgura | Crítica |
|---|---|---:|---:|---:|---:|---:|---:|:---:|
| F1 Viabilidad y reglas técnicas | — | 6 | 0 | 6 | 0 | 6 | 0 | sí |
| F2 Arquitectura y TDAs | F1 | 18 | 6 | 24 | 6 | 24 | 0 | sí |
| F3 Despacho priorizado y auditoría | F2 | 12 | 24 | 36 | 24 | 36 | 0 | sí |
| F4 Catálogo e indexación | F2 | 12 | 24 | 36 | 40 | 52 | 16 | no |
| F5 Red logística y ruteo | F2, F3 | 16 | 36 | 52 | 36 | 52 | 0 | sí |
| F6 Ordenamiento masivo y benchmark | F2 | 14 | 24 | 38 | 38 | 52 | 14 | no |
| F7 Pruebas, refactorización y cierre | F3, F4, F5, F6 | 20 | 52 | 72 | 52 | 72 | 0 | sí |
| W Versión web (W1, W2) | F3, F5 | 14 | 52 | 66 | 58 | 72 | 6 | no |

: Método de la ruta crítica con las horas estimadas como duración (ruta crítica: F1 → F2 → F3 → F5 → F7, 72 h). {#tbl:cpm}

| Fase | Plan | Real (primer intervalo a último commit) | Desviación del fin (días) | Commits | Entregable |
|------------------|---------|---------------------|------:|-------------|--------------------|
| F1 Viabilidad y reglas técnicas | 27/11 a 27/11 | 29/11/2026 17:37 a 29/11/2026 17:37 | +1.7 | `75d5ed1` | Solución que compila con 0 advertencias y analizador activo |
| F2 Arquitectura y TDAs | 27/11 a 28/11 | 29/11/2026 17:37 a 29/11/2026 17:52 | +0.7 | `f3e2aae` | Estructuras lineales y montículo con pruebas |
| F3 Despacho priorizado y auditoría | 28/11 a 28/11 | 29/11/2026 18:44 a 29/11/2026 19:06 | +0.8 | `dce1797` | Despacho por urgencia y auditoría revertible |
| F4 Catálogo e indexación | 28/11 a 29/11 | 29/11/2026 17:52 a 29/11/2026 18:13 | −0.2 | `d38e44f`, `1cd33aa` | Búsqueda exacta, listado ordenado y rangos de guías |
| F5 Red logística y ruteo | 29/11 a 29/11 | 29/11/2026 18:13 a 30/11/2026 00:07 | +0.0 | `5fbfccf`, `ff15476`, `ad7a8ed` | Rutas mínimas, carga de la flota y ciclo de reparto |
| F6 Ordenamiento masivo y benchmark | 29/11 a 30/11 | 29/11/2026 18:23 a 29/11/2026 22:25 | −1.1 | `eff94a7`, `02ab79d` | CSV del banco y gráficas |
| F7 Pruebas, refactorización y cierre | 30/11 a 02/12 | 29/11/2026 19:26 a 30/11/2026 17:48 | −2.3 | `bc842b0`, `10870a0`, `ccf117f`, `8b835b0`, `1ce8045`, `99103e0` | Documento técnico y entrega final |
| W Versión web (W1, W2) | No planeada | 30/11/2026 11:15 a 30/11/2026 12:56 | — | `dc111d4`, `3a27340` | Versión web local animada |

: Plan contra ejecución real por fase; la desviación es el fin real menos el fin planeado (git log). {#tbl:plan-real}

| Fase | Rol A | Rol B |
|------|------------------------------------------|------------------------------------------|
| F1 | Contratos de los TDAs | Esqueleto de la solución, analizador anti-colecciones, Directory.Build.props |
| F2 | Arreglo dinámico, lista doble, pila, colas, montículo, búsquedas | Pruebas de contrato y de propiedad |
| F3 | Clave de prioridad estable | Entidades con máquina de estados, buffers, despacho y auditoría con deshacer/rehacer |
| F4 | Tabla hash FNV-1a, AVL y ABB de comparación, búsquedas | Servicio de catálogo con tres índices |
| F5 | Grafo ponderado y Dijkstra con traza | Red de ejemplo, ruteo con cache, asignación best-fit y reparto |
| F6 | QuickSort de 3 vías, MergeSort, HeapSort y banco empírico | Gráficas y ajuste teórico |
| F7 | Trazas de AVL y hash | Consola, casos de borde, refactorización, CI y documento técnico |
| W | Trazas del montículo y de Dijkstra para animar | API mínima, interfaz HTML/CSS/JS y pruebas de integración |

: Actividades de los roles A y B por fase (ambos los asumió el mismo alumno). {#tbl:actividades}

| Fase | Alumno, rol A (estructuras) | Alumno, rol B (ingeniería de software) | Docente de Estructura de Datos | Docente de Ingeniería de Software |
|---|:---:|:---:|:---:|:---:|
| F1 Viabilidad y reglas técnicas | C | R/A | I | C |
| F2 Arquitectura y TDAs | R/A | C | C | I |
| F3 Despacho priorizado y auditoría | R | R/A | C | C |
| F4 Catálogo e indexación | R/A | C | C | I |
| F5 Red logística y ruteo | R | R/A | C | I |
| F6 Ordenamiento masivo y benchmark | R/A | I | C | I |
| F7 Pruebas, refactorización y cierre | C | R/A | I | C |
| W Versión web (W1, W2) | C | R/A | I | I |

: Matriz RACI por fase (supuesto de planeación; R realiza, A rinde cuentas, C se consulta, I se informa). {#tbl:raci}

| Fase | Horas rol A | Horas rol B | Total |
|---|---:|---:|---:|
| F1 Viabilidad y reglas técnicas | 2 | 4 | 6 |
| F2 Arquitectura y TDAs | 14 | 4 | 18 |
| F3 Despacho priorizado y auditoría | 4 | 8 | 12 |
| F4 Catálogo e indexación | 8 | 4 | 12 |
| F5 Red logística y ruteo | 8 | 8 | 16 |
| F6 Ordenamiento masivo y benchmark | 10 | 4 | 14 |
| F7 Pruebas, refactorización y cierre | 4 | 16 | 20 |
| Versión web (W1, W2) | 2 | 12 | 14 |
| **Total** | **52** | **60** | **112** |

: Horas estimadas por fase y rol (supuesto de planeación, docs/reporte/supuestos/costo_beneficio.json). {#tbl:horas}
