# Requerimientos

Los requerimientos se escribieron a partir de lo que el sistema REALMENTE hace hoy: los menús de la consola, los
servicios, la demostración guiada y las páginas y endpoints de la versión web. El catálogo está en
`docs/reporte/datos/requerimientos.json`. Cada requerimiento cita al menos un archivo y una prueba por su nombre real y,
cuando aplica, los endpoints HTTP tal como se registran en `src/Logistica.Web/Api`. El script
`scripts/reporte/verificar_trazabilidad.py` comprueba que cada archivo, prueba, endpoint y commit citado existe, y el
generador de este documento se detiene si alguno falta.

## Requerimientos funcionales

Son 31 requerimientos funcionales: 15 de prioridad Must, 14 Should y 2 Could, según la técnica MoSCoW (Must:
indispensable; Should: importante; Could: deseable; Won't: fuera de esta versión)<!-- fuente: docs/reporte/datos/requerimientos.json -->.
Los RF-01 a RF-19 describen las funciones del sistema y los RF-20 a RF-26 las de la versión web: dashboard, despacho con
el montículo animado, auditoría visual, red con Dijkstra animado, flota y reparto, errores como ProblemDetails y sesión
de demostración. Los RF-27 a RF-31 cubren las altas, consultas, cambios y bajas: alta manual de pedidos, consulta con
filtros e historial, búsqueda de guía con comparación de tiempos, clientes y vehículos. Las altas y bajas de clientes y
vehículos no pasan por la auditoría porque son catálogos; la cancelación de un pedido sí, y se puede deshacer. Cada
función de negocio se realiza tanto por consola como por web sobre los mismos servicios, como
indica la columna de interfaz de la @tbl:rf-traza.

<!-- incluir: generado/requerimientos_rf.md -->

<!-- incluir: generado/trazabilidad_rf.md -->

Como requerimientos **Won't** (fuera de esta versión) quedan la persistencia en base de datos, la autenticación de
usuarios, la publicación de la web en un servidor público y el uso de una red vial real; corresponden a las
limitaciones declaradas en la introducción.

## Requerimientos no funcionales

Los 12 requerimientos no funcionales de la @tbl:rnf tienen una meta medible y su evidencia. Las metas de rendimiento se
contrastan con el banco de pruebas empírico (sección 10.6): la búsqueda por guía tarda 219 ns con 100,000 guías, el
ordenamiento de 100,000 paquetes 27.7 ms de CPU y Dijkstra en un grafo de 50,000 vértices 47.8 ms, todos por debajo de
su meta<!-- fuente: benchmark/resultados/resumen.md -->. La restricción académica de construir las estructuras desde
cero no depende de la disciplina del programador: el analizador `Microsoft.CodeAnalysis.BannedApiAnalyzers` hace fallar
la compilación (error RS0030) si en `src` aparece una colección de la biblioteca estándar o LINQ, y el CI repite la
búsqueda con `grep` (mutación 2 de `docs/reporte/fuentes/mutaciones.md`).

<!-- incluir: generado/requerimientos_rnf.md -->
