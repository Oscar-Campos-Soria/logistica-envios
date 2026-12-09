# Estudio de viabilidad

> **Plan de Dirección de Proyecto.** Las secciones 3 a 7 (estudio de viabilidad, análisis costo/beneficio, matriz de
> riesgos, planificación y requerimientos) constituyen el Plan de Dirección de Proyecto, el entregable de la Fase 1 de
> la guía del proyecto integrador. Se conserva su numeración para no alterar las referencias del documento.

El estudio evalúa si el sistema puede construirse y operarse con los recursos disponibles, en tres dimensiones
principales (técnica, económica y operativa) y una complementaria (legal), como recomiendan Sommerville (2016) y
Pressman y Maxim (2020). Cada dimensión se juzga con criterios explícitos; cada criterio cita su evidencia (un archivo,
una prueba o una medición del repositorio) y termina en un dictamen. El sistema tiene dos capas de presentación sobre los mismos servicios: una
aplicación de consola (`src/Logistica.Consola`) y una versión web local (`src/Logistica.Web`, API mínima de ASP.NET
Core con HTML, CSS y JavaScript puros, servida en `http://localhost:5080` y sin dependencia de internet).

## Viabilidad técnica

**Plataforma y herramientas.** El sistema se construyó con las herramientas de la @tbl:herramientas (versiones instaladas en el
equipo de desarrollo).

| Herramienta | Versión | Uso |
|---|---|---|
| .NET SDK / runtime | 10.0.400 / 10.0.11 <!-- fuente: dotnet --version y benchmark/resultados/entorno.txt --> | Compilación y ejecución (C#) |
| ASP.NET Core (marco compartido) | 10.0.11 | API mínima de la versión web |
| xUnit / Microsoft.NET.Test.Sdk | 2.9.3 / 17.14.1 <!-- fuente: tests/Logistica.Tests/Logistica.Tests.csproj --> | Pruebas automatizadas |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.11 <!-- fuente: tests/Logistica.Tests/Logistica.Tests.csproj --> | Pruebas de integración HTTP en memoria |
| coverlet.collector | 6.0.4 | Cobertura de código |
| Microsoft.CodeAnalysis.BannedApiAnalyzers | 5.6.0 <!-- fuente: Directory.Build.props --> | Analizador que prohíbe las colecciones nativas |
| Python + matplotlib | 3.14.10 + 3.10.8 | Gráficas del banco de pruebas y de este documento |
| Graphviz | 14.1.4 | Diagramas generados desde el código |
| pandoc / LibreOffice | 3.7.0.2 / 26.2.7.3 | Generación de este documento (DOCX y PDF) |

: Herramientas y versiones del proyecto. {#tbl:herramientas}

**Hardware real de desarrollo.** Procesador AMD Ryzen 5 3450U con 8 núcleos lógicos, 5.7 GiB de memoria RAM y
Fedora Linux 44<!-- fuente: benchmark/resultados/entorno.txt -->. Es un equipo portátil de gama media: si en él se
ordenan 100,000 paquetes en 27.7 ms de CPU y se resuelve Dijkstra en un grafo de 50,000 vértices en 47.8
ms<!-- fuente: benchmark/resultados/resumen.md -->, cualquier computadora de oficina actual opera el sistema con holgura.

**Requisitos mínimos de operación.** Un equipo con sistema operativo compatible con .NET 10 (Windows, Linux o macOS),
el runtime de .NET 10 y, para la versión web, el marco compartido de ASP.NET Core y un navegador moderno. No se
necesita base de datos, servidor de aplicaciones, conexión a internet ni servicios de terceros: la versión web se sirve
desde el mismo equipo (`localhost`).

**Competencias necesarias.** Programación en C# orientada a objetos, estructuras de datos y análisis de complejidad,
pruebas automatizadas con xUnit, control de versiones con git y, para la capa web, HTTP, JSON y JavaScript con SVG.
Todas forman parte del perfil de la carrera y se aplicaron en el proyecto.

| Criterio | Evidencia | Cumple |
|---|---|:---:|
| Las herramientas son libres, maduras y están instaladas | @tbl:herramientas; el generador comprueba cada herramienta al iniciar (`scripts/generar_reporte.sh`) | Sí |
| El rendimiento cumple las metas en el equipo disponible | 100,000 paquetes ordenados en 27.7 ms de CPU; Dijkstra con 50,000 vértices en 47.8 ms<!-- fuente: benchmark/resultados/resumen.md --> | Sí |
| La calidad es verificable de forma automática | 1087 pruebas correctas y cobertura de 96.8 % de líneas<!-- fuente: docs/reporte/fuentes/pruebas.txt y cobertura.txt -->; CI en GitHub Actions | Sí |
| No se requieren servicios externos | Estado en memoria; la web solo escucha en `localhost` y no usa recursos de otro origen (`ArchivosEstaticosTests`) | Sí |
| El equipo domina las tecnologías | Las competencias de la carrera se aplicaron en los 7 proyectos de la solución | Sí |

: Criterios de la viabilidad técnica. {#tbl:viab-tecnica}

**Dictamen técnico: viable.** Todos los criterios se cumplen con evidencia en el repositorio (@tbl:viab-tecnica).

**Justificación de la versión web local.** La consola cubre todas las funciones, pero la versión web resulta más visual
para los operadores: muestra el montículo como árbol y arreglo, la red como mapa con Dijkstra animado y las pilas de
auditoría como cartas. Se eligió una web LOCAL por tres razones técnicas: (1) reutiliza los mismos servicios que la
consola, de modo que no hay lógica duplicada (el JavaScript solo dibuja lo que calcula C#); (2) no requiere servidor
público, dominio ni certificados; y (3) funciona sin internet porque no usa CDN ni recursos externos, lo que verifica la
prueba `Wwwroot_SinReferenciasExternas`.

## Viabilidad operativa

**Actores.** La @tbl:actores resume quién usa el sistema y cómo.

| Actor | Uso principal | Interfaz |
|---|---|---|
| Recepcionista de almacén | Registra pedidos, consulta guías en el catálogo | Consola (Recepción y despacho, Catálogo) |
| Despachador | Procesa la recepción, despacha por urgencia, cancela, ordena lotes | Consola y página web Recepción y despacho |
| Transportista | Sale a ruta, confirma entregas o registra entregas fallidas | Consola (Flota y carga) y página web Flota y reparto |
| Supervisor / auditor | Asigna carga, planifica recorridos, revisa la bitácora y deshace operaciones | Consola (Flota, Rutas, Auditoría) y páginas web Dashboard, Red y rutas, Auditoría |
| Expositor / evaluador | Ejecuta la demostración guiada y las páginas animadas | `--demo` en consola y versión web |

: Actores del sistema y su interfaz. {#tbl:actores}

**Capacitación estimada.** Una sesión práctica de tres horas por persona, apoyada en la demostración guiada (`--demo`)
y en la versión web, cuyas páginas muestran el efecto de cada operación sobre las estructuras. La cifra es un supuesto
del escenario económico<!-- fuente: docs/reporte/supuestos/costo_beneficio.json (capacitacion) -->.

**Resistencia al cambio.** Es previsible que el personal acostumbrado a decidir de memoria el orden de despacho y las
rutas desconfíe de un sistema que lo decide. Se mitiga con tres características del sistema: la auditoría con deshacer
y rehacer (ninguna decisión es irreversible), la explicación visible de cada decisión (la traza de Dijkstra y del
montículo en la web) y la validación de cada entrada en la consola, que vuelve a preguntar en lugar de terminar.

| Criterio | Evidencia | Cumple |
|---|---|:---:|
| Los usuarios y sus tareas están identificados | @tbl:actores y casos de uso de la sección 8 | Sí |
| La capacitación es acotada | Sesión de 3 horas por persona (supuesto del escenario económico) apoyada en `--demo` y en la web | Sí |
| Los errores del operador son recuperables | Deshacer y rehacer de la auditoría (RF-13); validación de cada entrada en la consola (RF-17) | Sí |
| Las decisiones del sistema son explicables | Trazas del montículo y de Dijkstra en la web (RF-18, RF-21, RF-23) | Sí |
| La resistencia al cambio está prevista | Medidas descritas arriba; riesgo organizacional R06 y R07 en la sección 5 | Parcial |

: Criterios de la viabilidad operativa. {#tbl:viab-operativa}

**Dictamen operativo: viable con capacitación.** El único criterio parcial es la resistencia al cambio, que solo se
puede confirmar con una prueba piloto con el personal (@tbl:viab-operativa).

## Viabilidad legal (complementaria)

**Licencias.** Todas las dependencias y herramientas son de código abierto y se verificaron en su repositorio o sitio
oficial (@tbl:licencias). El sistema no redistribuye ninguna de ellas: los paquetes de NuGet se descargan al compilar y las
herramientas del documento solo se usan en el equipo de desarrollo.

| Componente | Licencia | ¿Se redistribuye? |
|---|---|---|
| .NET (runtime y SDK) | MIT | No (lo instala el usuario) |
| ASP.NET Core | MIT | No (marco compartido instalado con .NET) |
| xUnit | Apache 2.0 | No (solo pruebas) |
| coverlet | MIT | No (solo pruebas) |
| Microsoft.CodeAnalysis.BannedApiAnalyzers | MIT | No (solo al compilar) |
| Microsoft.AspNetCore.Mvc.Testing y Microsoft.NET.Test.Sdk | MIT | No (solo pruebas) |
| matplotlib | Matplotlib License (basada en la licencia PSF) | No (solo documentación) |
| Graphviz | Eclipse Public License 2.0 | No (solo documentación) |
| pandoc | GPL versión 2 o posterior | No (solo documentación) |
| LibreOffice | Mozilla Public License 2.0 | No (solo documentación) |

: Licencias de dependencias y herramientas, verificadas el 30 de noviembre de 2026 en sus repositorios y sitios oficiales. {#tbl:licencias}

**Datos personales.** El sistema maneja nombres y domicilios de clientes, que son datos personales. En México los
regula la Ley Federal de Protección de Datos Personales en Posesión de los Particulares (LFPDPPP), publicada en el
Diario Oficial de la Federación el 20 de marzo de 2025 y reformada por última vez el 14 de noviembre de 2025 (Cámara
de Diputados, s.f.). De forma general, quien trate datos personales debe poner a disposición de sus titulares un aviso
de privacidad, tratarlos solo para la finalidad informada (en este caso, la entrega de envíos) y protegerlos con medidas
de seguridad. Esta sección describe obligaciones generales y no constituye asesoría legal.

En esta versión **solo hay datos ficticios**: los clientes los genera un generador con semilla fija
(`src/Logistica.Servicios/Simulacion/GeneradorDatos.cs`), el estado vive en memoria y la versión web escucha
únicamente en `localhost`. Antes de usar datos reales haría falta un aviso de privacidad, controles de acceso y una
política de conservación y borrado.

**Dictamen legal: viable con condiciones.** Las licencias permiten el uso sin redistribución y la versión actual no
trata datos reales; con datos reales se debe cumplir la LFPDPPP antes de operar.

## Viabilidad económica

El análisis completo está en la sección 4, sobre un **escenario hipotético** declarado como tal. En el escenario base,
la inversión inicial es de 7,000 MXN y el beneficio mensual de 4,654.87 MXN, con un VPN a 12 meses de 43,076.37 MXN y
una recuperación en 1.6 meses<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt (salida de scripts/reporte/costo_beneficio.py) -->.
El resultado depende sobre todo del bajo costo de desarrollo (tarifa de practicante): el VPN base llega a cero si ese
costo se multiplica por 7.99<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->.

| Criterio | Evidencia | Cumple |
|---|---|:---:|
| VPN mayor que cero a 12 meses con tasa de 12 % anual | 43,076.37 MXN en el escenario base<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt --> | Sí |
| Relación beneficio/costo mayor que 1 | 5.54<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt --> | Sí |
| Recuperación dentro del horizonte | 1.6 meses (descontada)<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt --> | Sí |
| El resultado resiste escenarios adversos | VPN de 20,732.80 MXN en el escenario pesimista y positivo con cada supuesto a ±20 % (tornado de la sección 4)<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt --> | Sí |
| Los datos provienen de una empresa real | No: todos los parámetros son supuestos declarados | No |

: Criterios de la viabilidad económica. {#tbl:viab-economica}

**Dictamen económico: viable en el escenario hipotético.** Los indicadores son positivos aun en el escenario pesimista,
pero el último criterio de la @tbl:viab-economica no se cumple: el dictamen debe confirmarse con datos reales.

## Conclusión de viabilidad

La @tbl:viabilidad reúne los cuatro dictámenes.

| Aspecto | Dictamen | Justificación |
|---|---|---|
| Técnico | Viable | Herramientas libres y maduras; el sistema ya funciona con las metas de rendimiento cumplidas en un portátil de gama media (secciones 7 y 10). |
| Operativo | Viable con capacitación | Actores identificados, sesión práctica de 3 horas, deshacer/rehacer y trazas visibles para reducir la resistencia al cambio. |
| Legal | Viable con condiciones | Licencias abiertas sin redistribución; con datos reales se requiere cumplir la LFPDPPP (aviso de privacidad y seguridad). |
| Económico | Viable en el escenario hipotético | VPN positivo en los tres escenarios de sensibilidad; sensible al costo de desarrollo (sección 4). |

: Dictamen de viabilidad. {#tbl:viabilidad}
