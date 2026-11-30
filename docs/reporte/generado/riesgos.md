<!-- Generado por scripts/reporte/riesgos.py desde docs/reporte/datos/riesgos.json. No editar a mano. -->

| ID | Riesgo | Categoría | P | I | Nivel | Residual (P × I) |
|------|------------------------------|----------|----:|----:|----------|---------------------------|
| R01 | Degradacion de QuickSort a tiempo cuadratico con datos repetidos u ordenados | Tecnico | 3 | 4 | **12 Medio** | 1 × 3 = 3 Bajo. Una entrada adversaria (McIlroy) aun provoca el peor caso cuadratico; esta documentado y probado. |
| R02 | Desbordamiento de la pila de llamadas por recursion profunda | Tecnico | 3 | 5 | **15 Alto** | 1 × 5 = 5 Bajo. Un grafo lineal de cientos de miles de vertices podria agotar la pila en ReconstruirRecursivo. |
| R03 | Fugas de memoria por referencias retenidas en estructuras (ranuras o enlaces sin limpiar) | Calidad | 3 | 3 | **9 Medio** | 1 × 3 = 3 Bajo. Mutaciones 1 y 4 de docs/reporte/fuentes/mutaciones.md: las pruebas las detectan. |
| R04 | Error en el calculo de caminos minimos (rutas mas largas o invalidas) | Tecnico | 2 | 5 | **10 Medio** | 1 × 5 = 5 Bajo. |
| R05 | Colisiones excesivas en la tabla hash con guias consecutivas | Tecnico | 3 | 3 | **9 Medio** | 1 × 3 = 3 Bajo. |
| R06 | Un solo integrante cubre los roles A y B del proyecto pensado para dos | Proyecto | 5 | 4 | **20 Alto** | 4 × 3 = 12 Medio. La carga sigue concentrada en una persona: se acepta. |
| R07 | Plazo corto (27 de noviembre a 2 de diciembre de 2026) | Proyecto | 4 | 4 | **16 Alto** | 3 × 3 = 9 Medio. La ejecucion real se concentro en dos dias (seccion 06). |
| R08 | Perdida del codigo por no tener respaldo remoto | Proyecto | 2 | 5 | **10 Medio** | 2 × 5 = 10 Medio. Al cierre de este documento la rama main aun no se ha publicado en el remoto: el riesgo sigue abierto hasta hacer push. |
| R09 | Cambios de alcance durante el desarrollo (por ejemplo, la version web agregada al final) | Proyecto | 4 | 3 | **12 Medio** | 2 × 2 = 4 Bajo. |
| R10 | Manejo de datos personales de clientes (nombre y domicilio) | Legal | 2 | 4 | **8 Medio** | 1 × 4 = 4 Bajo. Con datos reales se requeriria aviso de privacidad y medidas de seguridad (LFPDPPP). |
| R11 | Dependencia de herramientas externas (.NET 10, pandoc, LibreOffice, Graphviz, matplotlib) | Tecnico | 3 | 3 | **9 Medio** | 2 × 2 = 4 Bajo. |
| R12 | Mediciones de rendimiento contaminadas (JIT, recolector de basura, ruido del sistema) | Calidad | 4 | 3 | **12 Medio** | 2 × 2 = 4 Bajo. La jerarquia de cache sigue influyendo; se documenta en la seccion 10.6. |
| R13 | Concurrencia en la sesion web compartida (peticiones simultaneas sobre el mismo estado) | Tecnico | 3 | 4 | **12 Medio** | 1 × 4 = 4 Bajo. Mutacion 8: sin el candado la prueba falla (TransicionEstadoInvalidaException). |

: Matriz de riesgos cuantificada: nivel inicial y residual (fuente: docs/reporte/datos/riesgos.json). {#tbl:riesgos}

| ID | Estrategia y acción | Evidencia en el repositorio |
|------|----------------------------------------------|--------------------------------------------|
| R01 | **Mitigar.** Particion de 3 vias (Bentley-McIlroy), pivote por mediana de tres y corte a insercion en subarreglos de 16 o menos. | `src/Logistica.Estructuras/Ordenamiento/QuickSort.cs`; prueba `QuickSort_TresValoresDistintos_CasiLineal`; prueba `QuickSort_100000Elementos_MenosDe3NLog2NComparaciones` |
| R02 | **Mitigar.** QuickSort recursa solo sobre la zona menor (profundidad O(log n)); busqueda binaria iterativa; la reconstruccion recursiva del camino tiene profundidad L <= V y se prueba con 5,000 vertices. | `src/Logistica.Estructuras/Ordenamiento/QuickSort.cs`; prueba `Ordenar_MillonYaOrdenado_SinDesbordarLaPilaYProfundidadLogaritmica`; prueba `Ordenar_EntradaAdversaria_PeorCasoCuadraticoPeroPilaLogaritmica`; prueba `CaminoHacia_CaminoLinealDe5000Vertices_SeReconstruyeCompleto` |
| R03 | **Mitigar.** Limpiar con default cada ranura liberada y desenlazar los nodos; pruebas con WeakReference y de estabilidad con 2,000 ciclos de vida. | `tests/Logistica.Tests/Estructuras/LiberacionMemoriaTests.cs`; `tests/Logistica.Tests/Servicios/EstabilidadMemoriaTests.cs`; prueba `ArregloDinamico_EliminarEn_NoRetieneReferencias`; prueba `CiclosDeVida_DosMilSobreElMismoContexto_MemoriaSoloCreceLoRetenidoPorDiseno`; commit `10870a0` |
| R04 | **Mitigar.** Pruebas contra el ejemplo de Cormen y prueba de propiedad contra Floyd-Warshall en 50 grafos aleatorios; validacion de pesos no negativos. | `src/Logistica.Estructuras/NoLineales/Grafos/Algoritmos/Dijkstra.cs`; prueba `Calcular_GrafoDeCormen_DistanciasConocidas`; prueba `Propiedad_50GrafosAleatorios_DistanciasIgualQueFloydWarshallYCaminosValidos` |
| R05 | **Mitigar.** Dispersion FNV-1a con mezcla final, numero de cubetas potencia de 2 y rehash al superar el factor de carga 0.75. | `src/Logistica.Estructuras/NoLineales/Hash/TablaHash.cs`; `src/Logistica.Estructuras/NoLineales/Hash/DispersionFnv1a.cs`; prueba `Fnv1a_10000GuiasConsecutivas_CadenasCortas`; prueba `Agregar_100000Claves_FactorCargaSiempreAcotadoYRehashesLogaritmicos` |
| R06 | **Mitigar.** Plan por fases con entregables cortos, reglas permanentes en AGENTS.md, automatizacion (CI, generador del reporte, verificadores) para no depender de revisiones manuales. | `AGENTS.md`; `.github/workflows/ci.yml`; `scripts/generar_reporte.sh` |
| R07 | **Mitigar.** Priorizacion MoSCoW de requerimientos y entregas por fase con un commit cada una. | `docs/reporte/supuestos/cronograma.json`; commit `75d5ed1`; commit `8b835b0` |
| R08 | **Mitigar.** Repositorio git con un commit por fase y remoto de GitHub configurado (origin). | `.github/workflows/ci.yml`; commit `3a27340` |
| R09 | **Mitigar.** Arquitectura por capas: la web reutiliza los servicios sin duplicar logica (composicion comun SistemaLogistica) y se entrego en checkpoints separados (W1, W2) sin romper las pruebas existentes. | `src/Logistica.Servicios/Composicion/SistemaLogistica.cs`; prueba `Interactivo_GuionCompleto_GenerarProcesarDespacharDeshacerYSalir`; commit `dc111d4`; commit `3a27340` |
| R10 | **Evitar.** En esta version solo hay datos ficticios generados con semilla, sin persistencia, y la web escucha solo en localhost. | `src/Logistica.Servicios/Simulacion/GeneradorDatos.cs`; `src/Logistica.Web/Program.cs`; prueba `MismaSemilla_MismosDatos_YOtraSemillaDatosDistintos` |
| R11 | **Mitigar.** El generador verifica cada herramienta al inicio y falla con un mensaje claro; todas son libres y se registran sus versiones. | `scripts/generar_reporte.sh`; `benchmark/resultados/entorno.txt` |
| R12 | **Mitigar.** Release, calentamiento, preparacion fuera de lo medido, GC forzado entre repeticiones, tiempo de CPU, medianas y TieredCompilation desactivado. | `src/Logistica.Benchmark/Infraestructura/Medidor.cs`; `src/Logistica.Benchmark/Logistica.Benchmark.csproj`; `benchmark/resultados/entorno.txt`; prueba `Medidor_PreparaFueraDeLoMedido_YCalientaUnaVez`; commit `02ab79d` |
| R13 | **Mitigar.** Una sola sesion SesionDemo protegida por SemaphoreSlim(1, 1): cada peticion se ejecuta completa antes de la siguiente. | `src/Logistica.Web/Sesion/SesionDemo.cs`; `docs/reporte/fuentes/mutaciones.md`; prueba `Despachar_VeintePeticionesConcurrentes_NoCorrompenElEstado`; commit `dc111d4` |

: Estrategia, acción y evidencia de cada riesgo. {#tbl:riesgos-respuesta}
