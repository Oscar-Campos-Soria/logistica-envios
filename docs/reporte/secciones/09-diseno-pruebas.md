# Diseño de pruebas

## Estrategia

La verificación sigue una pirámide: muchas pruebas unitarias rápidas en la base y menos pruebas, más costosas, en los
niveles superiores. Las 1087 pruebas de esta generación (todas correctas) se reparten por área así: 584 de
estructuras, 184 de dominio, 186 de servicios, 73 de consola, 40 de la versión web, 19 del banco de pruebas y 1 de
humo<!-- fuente: docs/reporte/fuentes/resultados_pruebas.tsv y pruebas.txt -->. Los niveles son:

1. **Unitarias:** cada estructura y cada operación pública, incluidos sus casos de borde (vacía, un elemento,
   duplicados, capacidad y redimensionamiento, entradas inválidas), con la nomenclatura `Metodo_Escenario_ResultadoEsperado`.
2. **De propiedad:** secuencias aleatorias con semilla fija ejecutadas a la vez sobre la estructura propia y sobre una
   colección nativa usada como oráculo (permitida solo en las pruebas), por ejemplo 20,000 operaciones sobre los tres
   diccionarios contra `Dictionary<,>` o Dijkstra contra Floyd-Warshall.
3. **De integración:** servicios combinados (de 30 pedidos y 3 vehículos hasta el deshacer final) y, en la web,
   pruebas HTTP con un servidor en memoria (`WebApplicationFactory<Program>` de `Microsoft.AspNetCore.Mvc.Testing`):
   cada prueba crea su propia aplicación, envía peticiones reales y comprueba códigos HTTP, JSON y ProblemDetails. Son 21
   pruebas HTTP (`ApiWebTests`, `ApiRedFlotaTests` y `ApiAbcTests`)<!-- fuente: docs/reporte/fuentes/resultados_pruebas.tsv -->.
4. **De consola:** la aplicación completa con una consola simulada: secuencias de entrada completas, 500 líneas de entrada basura y
   la demostración guiada.
5. **De concurrencia:** `Despachar_VeintePeticionesConcurrentes_NoCorrompenElEstado` lanza 20 despachos simultáneos
   contra la sesión web compartida y exige 20 folios distintos y contadores exactos.
6. **De archivos estáticos:** `ArchivosEstaticosTests` (14 ejecuciones) comprueba que `index.html`, los módulos
   JavaScript y la hoja de estilos se sirven con su tipo de contenido y que ningún archivo de `wwwroot` contiene
   direcciones `http(s)://` ni recursos de otro origen<!-- fuente: docs/reporte/fuentes/resultados_pruebas.tsv -->.
7. **De mutación («meter un error»):** se introducen errores a propósito y se exige que alguna prueba falle; los 13 casos
   registrados están en `docs/reporte/fuentes/mutaciones.md`, incluidos el candado de la sesión web y una casilla sin
   limpiar en la cola circular, que detecta la prueba de escritorio.
8. **De memoria:** `WeakReference` para comprobar que las estructuras no retienen objetos, y 2,000 ciclos de vida de
   pedidos con un residual de 7.6 B por ciclo en Debug y −3.6 B en Release, frente a un umbral de 64
   B<!-- fuente: docs/reporte/fuentes/salidas_pruebas_debug.txt y salidas_pruebas_release.txt -->.
9. **De estrés y rendimiento:** 29 ejecuciones con 100,000 elementos (AVL, tabla hash, búsquedas y los tres
   ordenamientos con varios patrones) y QuickSort con un millón de elementos sin desbordar la pila; las mediciones de
   tiempo se hacen aparte, en el banco de pruebas empírico (sección 10.6)<!-- fuente: docs/reporte/fuentes/resultados_pruebas.tsv -->.

**Herramientas.** xUnit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1, coverlet 6.0.4 para la cobertura,
Microsoft.AspNetCore.Mvc.Testing 10.0.11 para las pruebas HTTP y los scripts `scripts/cobertura.py`,
`scripts/metricas_codigo.py` y `scripts/verificar_readme.py`.

**Entorno.** El mismo equipo de desarrollo de la sección 3 (AMD Ryzen 5 3450U, 5.7 GiB de RAM, Fedora Linux 44, .NET
10.0.11)<!-- fuente: benchmark/resultados/entorno.txt -->, en configuración Debug (la predeterminada de `dotnet test`).
Las pruebas de asignación de memoria se ejecutan también en Release, porque en Debug el compilador JIT agrega
asignaciones propias.

**Criterios de entrada.** La solución compila con 0 advertencias (las advertencias se tratan como errores) y el
analizador anti-colecciones no reporta usos prohibidos.

**Criterios de salida.** El 100 % de las pruebas pasa, la cobertura de líneas es de al menos 90 %, el `grep` del CI
está limpio, `metricas_codigo.py` no reporta infractores nuevos y la trazabilidad de requerimientos, riesgos y casos de
prueba no tiene referencias rotas.

## Casos de prueba representativos

La @tbl:casos incluye OBLIGATORIAMENTE los casos de borde de la fase 7: grafos no conexos, pilas vacías, desbordamientos
(pila con capacidad, buffer estático e historial lleno), colas vacías, claves duplicadas e inexistentes y argumentos
inválidos. Agrega además casos de reglas de negocio, propiedad, estrés, memoria, integración HTTP, concurrencia y
archivos estáticos. La columna «resultado obtenido» no se escribió a mano: sale de la ejecución real de `dotnet test`
(archivo TRX convertido a `docs/reporte/fuentes/resultados_pruebas.tsv`), y si una prueba agrupa varios casos (`Theory`)
se indica cuántos pasaron.

<!-- incluir: generado/casos_prueba.md -->

## Resultados

- **Total:** 1087 pruebas, 0 fallidas<!-- fuente: docs/reporte/fuentes/pruebas.txt -->.
- **Cobertura:** 96.8 % de líneas y 92.9 % de ramas en total; la capa web tiene 97.8 % de líneas y 87.5 % de ramas
  (@tbl:cobertura)<!-- fuente: docs/reporte/fuentes/cobertura.txt -->.
- **Estrés:** las 29 ejecuciones con 100,000 elementos pasan, y QuickSort ordena un millón de elementos ya ordenados o en
  orden inverso con profundidad de recursión logarítmica<!-- fuente: docs/reporte/fuentes/resultados_pruebas.tsv -->.
- **Calidad del código:** 0 métodos de más de 40 líneas, 0 tipos de más de 400 líneas, 0 archivos con más de un tipo
  público y 3 constructores con más de cuatro parámetros (`Paquete`, `ResultadoAsignacion` y
  `RecorridoVehiculo`)<!-- fuente: docs/reporte/fuentes/metricas.txt -->.

**Integración continua.** El archivo `.github/workflows/ci.yml` define un trabajo en `ubuntu-latest` que restaura,
compila en Release con advertencias como errores, ejecuta las pruebas con cobertura y publica el resumen. También busca
con `grep` colecciones nativas, LINQ, supresiones de advertencias y `DateTime.Now` fuera de los lugares permitidos,
verifica las rutas citadas en el README, corre el banco de pruebas en modo rápido y publica sus resultados como
artefacto. **El flujo aún no ha corrido en GitHub**: el repositorio tiene configurado el remoto, pero la rama `main`
todavía no se ha publicado, así que no hay ejecuciones registradas. La compilación, las pruebas, el `grep` y la
verificación del README se ejecutaron localmente con los mismos comandos.
