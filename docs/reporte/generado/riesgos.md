<!-- Generado por scripts/reporte/riesgos.py desde docs/reporte/datos/riesgos.json. No editar a mano. -->

| ID | Riesgo | Categoría | Causa | Evento | Consecuencia |
|----|--------------|-----------|------------|------------|--------------|
| R01 | Degradación de QuickSort a tiempo cuadrático con datos repetidos u ordenados | Tecnológico | Pivote mal elegido ante datos repetidos u ordenados | QuickSort degrada a tiempo cuadrático | El ordenamiento de lotes se vuelve lento y se incumple la meta de rendimiento |
| R02 | Desbordamiento de la pila de llamadas por recursión profunda | Tecnológico | Recursión sin cota de profundidad | Se agota la pila de llamadas (StackOverflowException) | El proceso termina sin posibilidad de capturar el error |
| R03 | Fugas de memoria por referencias retenidas en estructuras (ranuras o enlaces sin limpiar) | Tecnológico | Ranuras o enlaces que no se limpian al eliminar | Las estructuras retienen objetos ya eliminados | La memoria crece durante una ejecución larga |
| R04 | Error en el cálculo de caminos mínimos (rutas más largas o inválidas) | Tecnológico | Error en la relajación o en el montículo de Dijkstra | Se calcula una ruta que no es mínima o es inválida | Más kilómetros recorridos y pérdida de confianza en el sistema |
| R05 | Colisiones excesivas en la tabla hash con guías consecutivas | Tecnológico | Función de dispersión pobre ante guías consecutivas | Se forman cadenas largas en la tabla hash | Las búsquedas exactas degradan a tiempo lineal |
| R06 | Un solo integrante cubre los roles A y B del proyecto pensado para dos | Organizacional | El equipo es de una sola persona | Sobrecarga de trabajo y retraso | Entregables incompletos |
| R07 | Plazo corto (27 de noviembre a 2 de diciembre de 2026) | Organizacional | Calendario de seis días | No terminar todas las fases a tiempo | Entrega parcial |
| R08 | Pérdida del código por no tener respaldo remoto | Operativo | El código vive en un solo equipo | Falla del disco o borrado accidental | Pérdida del trabajo |
| R09 | Cambios de alcance durante el desarrollo (por ejemplo, la versión web agregada al final) | Organizacional | Se agregan requerimientos durante el desarrollo | Replanificación del trabajo | Retraso o lógica duplicada entre interfaces |
| R10 | Manejo de datos personales de clientes (nombre y domicilio) | Legal | El sistema maneja nombres y domicilios | Tratamiento de datos personales sin aviso de privacidad | Sanción conforme a la LFPDPPP y daño a la reputación |
| R11 | Dependencia de herramientas externas (.NET 10, pandoc, LibreOffice, Graphviz, matplotlib) | Tecnológico | Dependencia de herramientas de terceros | Una herramienta falta o cambia de versión | No se compila el sistema o no se regenera el documento |
| R12 | Mediciones de rendimiento contaminadas (JIT, recolector de basura, ruido del sistema) | Tecnológico | JIT, recolector de basura y ruido del sistema | Mediciones de tiempo sesgadas | Conclusiones de complejidad equivocadas |
| R13 | Concurrencia en la sesión web compartida (peticiones simultáneas sobre el mismo estado) | Tecnológico | Una sola sesión web compartida por todas las peticiones | Dos peticiones simultáneas modifican el mismo estado | Pedidos duplicados o contadores incoherentes |

: Registro de riesgos, identificación (fuente: docs/reporte/datos/riesgos.json). {#tbl:riesgos}

| ID | P | I | Exposición | Nivel | Disparador |
|----|---:|---:|-----------:|--------|------------------------------|
| R01 | 3 | 4 | 12 | Medio | Las comparaciones medidas superan 3 n log₂ n en la prueba de 100,000 elementos o en el banco |
| R02 | 3 | 5 | 15 | Alto | Falla la prueba de QuickSort con un millón de elementos o un grafo lineal muy grande |
| R03 | 3 | 3 | 9 | Medio | Una prueba con WeakReference falla o el residual supera 64 B por ciclo |
| R04 | 2 | 5 | 10 | Medio | Diferencia con Floyd-Warshall en la prueba de propiedad |
| R05 | 3 | 3 | 9 | Medio | Cadena máxima mayor que 8 o factor de carga mayor que 0.75 en el banco |
| R06 | 5 | 4 | 20 | Alto | Una fase supera su fecha de fin planeada |
| R07 | 4 | 4 | 16 | Alto | El fin real de una fase es posterior al planeado |
| R08 | 2 | 5 | 10 | Medio | Una jornada termina sin push al remoto |
| R09 | 4 | 3 | 12 | Medio | Llega una solicitud de alcance nueva |
| R10 | 2 | 4 | 8 | Medio | Se decide operar con datos reales |
| R11 | 3 | 3 | 9 | Medio | El generador aborta en la verificación de herramientas |
| R12 | 4 | 3 | 12 | Medio | R² menor que 0.95 en un ajuste o dispersión alta entre repeticiones |
| R13 | 3 | 4 | 12 | Medio | Falla la prueba de 20 peticiones concurrentes |

: Registro de riesgos, análisis cualitativo y cuantitativo (exposición = P × I; bajo de 1 a 6, medio de 8 a 12, alto de 15 a 25). {#tbl:riesgos-analisis}

| ID | Estrategia | Plan de mitigación | Plan de contingencia | Responsable |
|----|-----------|------------------------|------------------|-------------|
| R01 | Mitigar | Partición de 3 vías (Bentley-McIlroy), pivote por mediana de tres y corte a inserción en subarreglos de 16 o menos. | Ordenar el lote con MergeSort o HeapSort, ya implementados y probados | Alumno (rol A) |
| R02 | Mitigar | QuickSort aplica la recursión solo a la zona menor (profundidad O(log n)); búsqueda binaria iterativa; la reconstrucción recursiva del camino tiene profundidad L <= V y se prueba con 5,000 vértices. | Sustituir la reconstrucción recursiva del camino por la versión iterativa con pila propia | Alumno (rol A) |
| R03 | Mitigar | Limpiar con default cada ranura liberada y desenlazar los nodos; pruebas con WeakReference y de estabilidad con 2,000 ciclos de vida. | Localizar la referencia con la prueba de estabilidad y limpiarla | Alumno (rol A) |
| R04 | Mitigar | Pruebas contra el ejemplo de Cormen y prueba de propiedad contra Floyd-Warshall en 50 grafos aleatorios; validación de pesos no negativos. | Vaciar la caché de rutas y recalcular; corregir con ayuda de la traza | Alumno (rol A) |
| R05 | Mitigar | Dispersión FNV-1a con mezcla final, número de cubetas potencia de 2 y rehash al superar el factor de carga 0.75. | Cambiar la función de dispersión a través de IFuncionDispersion | Alumno (rol A) |
| R06 | Mitigar | Plan por fases con entregables cortos, reglas permanentes en AGENTS.md, automatización (CI, generador del reporte, verificadores) para no depender de revisiones manuales. | Reducir el alcance a los requerimientos Must (MoSCoW) | Alumno (roles A y B) |
| R07 | Mitigar | Priorización MoSCoW de requerimientos y entregas por fase con un commit cada una. | Priorizar los requerimientos Must y posponer los Could | Alumno (roles A y B) |
| R08 | Mitigar | Repositorio git con un commit por fase, publicado en GitHub (origin/main) con integración continua. | Restaurar desde GitHub (origin/main) y volver a ejecutar el CI | Alumno (rol B) |
| R09 | Mitigar | Arquitectura por capas: la web reutiliza los servicios sin duplicar lógica (composición común SistemaLogistica) y se entregó en checkpoints separados (W1, W2) sin romper las pruebas existentes. | Congelar el alcance y entregar el cambio en un checkpoint aparte | Alumno (rol B) |
| R10 | Evitar | En esta versión solo hay datos ficticios generados con semilla, sin persistencia, y la web escucha solo en localhost. | Anonimizar los datos y publicar el aviso de privacidad antes de operar | Alumno (rol B) |
| R11 | Mitigar | El generador verifica cada herramienta al inicio y falla con un mensaje claro; todas son libres y se registran sus versiones. | Fijar las versiones registradas y usar el PDF versionado mientras se corrige | Alumno (rol B) |
| R12 | Mitigar | Release, calentamiento, preparación fuera de lo medido, GC forzado entre repeticiones, tiempo de CPU, medianas y TieredCompilation desactivado. | Aumentar repeticiones y contrastar con el conteo de comparaciones, que no depende del reloj | Alumno (rol A) |
| R13 | Mitigar | Una sola sesión SesionDemo protegida por SemaphoreSlim(1, 1): cada petición se ejecuta completa antes de la siguiente. | Serializar con el candado y reiniciar la sesión de demostración | Alumno (rol B) |

: Registro de riesgos, respuesta planificada. {#tbl:riesgos-respuesta}

| ID | Evidencia en el repositorio | Residual (P × I) |
|----|------------------------------|--------------------|
| R01 | `src/Logistica.Estructuras/Ordenamiento/QuickSort.cs`; prueba `QuickSort_TresValoresDistintos_CasiLineal`; prueba `QuickSort_100000Elementos_MenosDe3NLog2NComparaciones` | 1 × 3 = 3 Bajo. Una entrada adversaria (McIlroy) aún provoca el peor caso cuadrático; esta documentado y probado. |
| R02 | `src/Logistica.Estructuras/Ordenamiento/QuickSort.cs`; prueba `Ordenar_MillonYaOrdenado_SinDesbordarLaPilaYProfundidadLogaritmica`; prueba `Ordenar_EntradaAdversaria_PeorCasoCuadraticoPeroPilaLogaritmica`; prueba `CaminoHacia_CaminoLinealDe5000Vertices_SeReconstruyeCompleto` | 1 × 5 = 5 Bajo. Un grafo lineal de cientos de miles de vértices podría agotar la pila en ReconstruirRecursivo. |
| R03 | `tests/Logistica.Tests/Estructuras/LiberacionMemoriaTests.cs`; `tests/Logistica.Tests/Servicios/EstabilidadMemoriaTests.cs`; prueba `ArregloDinamico_EliminarEn_NoRetieneReferencias`; prueba `CiclosDeVida_DosMilSobreElMismoContexto_MemoriaSoloCreceLoRetenidoPorDiseno`; commit `10870a0` | 1 × 3 = 3 Bajo. Mutaciones 1 y 4 de docs/reporte/fuentes/mutaciones.md: las pruebas las detectan. |
| R04 | `src/Logistica.Estructuras/NoLineales/Grafos/Algoritmos/Dijkstra.cs`; prueba `Calcular_GrafoDeCormen_DistanciasConocidas`; prueba `Propiedad_50GrafosAleatorios_DistanciasIgualQueFloydWarshallYCaminosValidos` | 1 × 5 = 5 Bajo. |
| R05 | `src/Logistica.Estructuras/NoLineales/Hash/TablaHash.cs`; `src/Logistica.Estructuras/NoLineales/Hash/DispersionFnv1a.cs`; prueba `Fnv1a_10000GuiasConsecutivas_CadenasCortas`; prueba `Agregar_100000Claves_FactorCargaSiempreAcotadoYRehashesLogaritmicos` | 1 × 3 = 3 Bajo. |
| R06 | `AGENTS.md`; `.github/workflows/ci.yml`; `scripts/generar_reporte.sh` | 4 × 3 = 12 Medio. La carga sigue concentrada en una persona: se acepta. |
| R07 | `docs/reporte/supuestos/cronograma.json`; commit `75d5ed1`; commit `8b835b0` | 3 × 3 = 9 Medio. La ejecución real se concentró en dos días (sección 06). |
| R08 | `.github/workflows/ci.yml`; commit `99103e0` | 1 × 5 = 5 Bajo. La rama main está publicada en GitHub y el CI corrió con éxito sobre el commit 99103e0. |
| R09 | `src/Logistica.Servicios/Composicion/SistemaLogistica.cs`; prueba `Interactivo_GuionCompleto_GenerarProcesarDespacharDeshacerYSalir`; commit `dc111d4`; commit `3a27340` | 2 × 2 = 4 Bajo. |
| R10 | `src/Logistica.Servicios/Simulacion/GeneradorDatos.cs`; `src/Logistica.Web/Program.cs`; prueba `MismaSemilla_MismosDatos_YOtraSemillaDatosDistintos` | 1 × 4 = 4 Bajo. Con datos reales se requeriría aviso de privacidad y medidas de seguridad (LFPDPPP). |
| R11 | `scripts/generar_reporte.sh`; `benchmark/resultados/entorno.txt` | 2 × 2 = 4 Bajo. |
| R12 | `src/Logistica.Benchmark/Infraestructura/Medidor.cs`; `src/Logistica.Benchmark/Logistica.Benchmark.csproj`; `benchmark/resultados/entorno.txt`; prueba `Medidor_PreparaFueraDeLoMedido_YCalientaUnaVez`; commit `02ab79d` | 2 × 2 = 4 Bajo. La jerarquía de cache sigue influyendo; se documenta en la sección 10.6. |
| R13 | `src/Logistica.Web/Sesion/SesionDemo.cs`; `docs/reporte/fuentes/mutaciones.md`; prueba `Despachar_VeintePeticionesConcurrentes_NoCorrompenElEstado`; commit `dc111d4` | 1 × 4 = 4 Bajo. Mutación 8: sin el candado la prueba falla (TransicionEstadoInvalidaException). |

: Registro de riesgos, evidencia de la mitigación y riesgo residual. {#tbl:riesgos-residual}
