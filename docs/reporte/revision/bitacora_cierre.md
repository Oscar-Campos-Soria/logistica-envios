# Bitácora de cierre (orden de trabajo final)

## Fase 0 — Diagnóstico (2026-12-08, sin modificaciones)

Comandos: `git status --short`, `git log --oneline | head -15`, `git fetch && git log origin/main..main --oneline`,
`dotnet build Logistica.slnx -c Release`, `dotnet test Logistica.slnx`, grep del CI, `python3 scripts/metricas_codigo.py`,
`python3 scripts/verificar_readme.py`, `bash scripts/generar_reporte.sh`, `hunspell -d es_MX -l` sobre el texto del PDF y
el README, consulta de la API de GitHub Actions (`docs/reporte/fuentes/ci.txt`).

Resultados: build 0 advertencias y 0 errores; 1087 pruebas correctas; grep del CI limpio; `verificar_readme.py` 0
faltantes; generador: 116 páginas con 3 avisos (logo, capturas, video). `main` está publicada (`origin/main` = `99103e0`) y
el CI corrió una vez con éxito. Los cambios del checkpoint W3 siguen sin commit.

| Hallazgo | Ubicación | Severidad | Acción propuesta |
|---|---|---|---|
| Método de más de 40 líneas (42), introducido en W3; la entrega de W3 reportó 0 por error | `src/Logistica.Servicios/AsignacionCarga/ServicioAsignacionCarga.cs:80` (`AsignarPendientes`) | Alta | Extraer la validación de capacidad a un método; pruebas en verde |
| Referencias a video (aviso del generador, `video_url`, Entregable 3 y criterio 5 en el Anexo A, criterio 5 en el README) | `README.md`, `docs/reporte/datos.json`, `docs/reporte/datos/anexo_cumplimiento.json`, `01-resumen-ejecutivo.md`, `scripts/generar_reporte.sh`, `scripts/reporte/preparar.py` | Alta | Eliminar todas (restricción 1) |
| Prosa sin acentos: el README completo y los textos de `datos/*.json` (requerimientos, riesgos, casos de prueba, anexo, supuestos) que llegan a las tablas del PDF | `README.md`, `docs/reporte/datos/*.json`, `docs/reporte/supuestos/*.json`, títulos y pies que generan los scripts | Alta | Corrección sistemática con hunspell (es_MX), solo en prosa |
| Tabla de cobertura del README desactualizada (96.4 % / 93.9 %, sin Logistica.Web) | `README.md:225-232` | Media | Regenerar desde `docs/reporte/fuentes/cobertura.txt` (96.8 % / 92.9 %) |
| README: "6 proyectos en capas" en la rúbrica y "reparto en el checkpoint 9b (sin commit todavia)" | `README.md:385`, `README.md:396` | Media | Siete proyectos; commit `ad7a8ed` |
| Nombre incompleto en el README ("Oscar Campos Soria", sin matrícula) | `README.md`, sección Autor | Media | Nombre completo y matrícula |
| Metadatos del PDF sin autor ni asunto confiables | `scripts/reporte/preparar.py`, `docx_a_pdf.py` | Media | Fijar título, autor y asunto desde `datos.json` y verificar con `pdfinfo` |
| Faltan diagramas del catálogo 2.2 (D1, D2, D4, D6, D9 con interfaces, D10, D11, G1, G2, G4, G5, G7, R2, R3, P1–P4) | `docs/reporte/` | Alta | Generarlos con scripts versionados |
| Figuras con títulos dentro de la imagen y letra pequeña al ancho de página (diagramas de clases, Gantt, gráficas del banco) | `docs/reporte/img/` | Media | Aplicar el estándar 2.1 (sin título interno, ≥ 8 pt, Okabe-Ito, APA) |
| Pies de figura y tabla abajo, no en formato APA 7; sin índices de figuras y tablas | `scripts/reporte/preparar.py`, plantilla | Media | Título APA arriba, nota abajo, índices tras el índice general |
| Requerimientos sin formato IEEE 830 (sin entradas, proceso, salidas ni fuente) | `docs/reporte/secciones/07-requerimientos.md` | Alta | Reestructurar como ERS IEEE 830 |
| Registro de riesgos sin causa, evento, consecuencia, disparador, contingencia ni responsable | `docs/reporte/datos/riesgos.json` | Media | Completar el registro |
| Sin registro de ejecución de pruebas ni registro de defectos | `09-diseno-pruebas.md` | Media | Agregar con datos de la corrida y del historial de git |
| "guiones interactivos" en la prosa de la sección 9 | `09-diseno-pruebas.md:19` | Baja | Reformular (los identificadores `GuionDemostracion` y `Interactivo_GuionCompleto...` son nombres de código: falsos positivos) |

## Fase 1 — Correcciones

| Acción | Verificación |
|---|---|
| `AsignarPendientes` reducido a menos de 40 líneas (se extrajo `ExcedeLaFlota` y se unificaron las salidas por historial lleno), sin cambio de comportamiento | `python3 scripts/metricas_codigo.py --sin-detalle`: 0 métodos de más de 40 líneas; `dotnet test`: 1087 correctas |
| Eliminadas todas las referencias a video: `video_url` de `datos.json`, `texto_video` de `preparar.py`, el bloque del generador, la línea del resumen ejecutivo y del README, el Entregable 3 y el criterio 5 del Anexo A y de la tabla de rúbrica del README | `grep -rniE "video\|youtube\|guion\|grabaci" README.md docs/reporte scripts`: solo falsos positivos (nombres de código `GuionDemostracion.cs` e `Interactivo_GuionCompleto...`, y "guiones" con el sentido de signos `-` en un comentario) |
| Identidad: nombre completo y matrícula en la portada, el resumen ejecutivo y el README (Autor); `docx_a_pdf.py` fija título, autor, asunto y palabras clave del PDF desde `datos.json` | `pdfinfo`: Title, Author "Oscar Uriel Campos Soria" y Subject con la matrícula |
| README: tabla de cobertura con Logistica.Web (96.8 % / 92.9 %), 7 proyectos, commit del reparto (`ad7a8ed`), fila de la fase extra web, rúbrica sin el criterio de video | `python3 scripts/verificar_readme.py`: 0 faltantes |
| Ortografía: nuevo `scripts/reporte/ortografia.py` (mapa construido con hunspell es_MX y revisado a mano; protege código, rutas, identificadores y referencias `@fig/@tbl`); aplicado al README, secciones y JSON de datos; el generador lo aplica a `generado/*.md`. Revisión adicional de formas que hunspell acepta por ser verbos (catalogo, auditoria, lineas, limite, numero, indice, ultimo, pagina…) y de los casos ambiguos esta/está, mas/más, aun/aún, que/qué, donde/dónde | `hunspell -d es_MX -l`; revisión de los cambios con `git diff --word-diff` (se revirtieron 3 falsos "qué/dónde" relativos) |
| Formato APA 7 de figuras y tablas (etiqueta en negritas y título en cursiva arriba, nota abajo) e índices de figuras y de tablas después del índice general, alimentados por estilos de párrafo | `pdftotext`: índices con número de página |

## Fase 2 — Diagramas

Estándar común en `scripts/reporte/diagramas/estilo.py` (paleta Okabe-Ito, Liberation Sans, 300 dpi, sin título dentro
de la imagen y un `.png.json` por figura con su letra mínima y su ancho natural). `preparar.py` coloca cada figura sin
`width` explícito en la página vertical si su letra impresa queda en 8 pt o más; si no, sola en una página horizontal
(márgenes de 2 cm), y deja `revision/anchos_impresos.json` para el control de figuras.

| Figura | Archivo | Fuente de verdad | Generador |
|---|---|---|---|
| D1 Contexto (DFD 0) | `dfd_contexto.png` | `analista.py` (flujos y procesos) | `scripts/reporte/diagramas/analista.py` |
| D2 DFD nivel 1 (Yourdon/DeMarco, 7 procesos, 6 almacenes, balanceado) | `dfd_nivel1.png` | idem; balance comprobado | idem |
| D3 Casos de uso (3 subsistemas, 5 actores, include/extend) | `casos_uso_{almacen,ruteo,admin}.png` | `datos/casos_uso.json` (RF, endpoints y métodos) | idem |
| D4 Actividades con carriles | `actividades_pedido.png` | métodos de servicios | `actividades.py` |
| D5 Secuencias (alta de pedido web y asignación web) | `secuencia_alta_pedido_web.png`, `secuencia_asignar_carga_web.png` | métodos y campos reales | `scripts/reporte/secuencia.py` |
| D6 Modelo de dominio con multiplicidades | `modelo_dominio.png` | propiedades de las entidades | `analista.py` |
| D7 Clases por paquete (19 diagramas pequeños) | `clases_*.png` | reflexión sobre los ensamblados | `--exportar-diagramas` (C#) |
| D8 Estados del pedido (10 transiciones con evento y guarda) y del vehículo | `estados_pedido.png`, `estados_vehiculo.png` | matriz de `TransicionesPedido` | `--exportar-diagramas` (C#) |
| D9 Componentes (7 proyectos, interfaces provistas y requeridas) | `componentes.png` | `.csproj` e interfaces del código | `analista.py` |
| D10 Despliegue | `despliegue.png` | `Program.cs` (localhost:5080), `SesionDemo` | `analista.py` |
| D11 Modelo lógico de datos (dónde vive cada entidad) | `modelo_datos.png` | campos de los servicios | `analista.py` |
| G1 EDT | `edt.png` | `supuestos/cronograma.json` | `analista.py` |
| G2 PERT/CPM | `pert.png` | horas por fase y dependencias | `scripts/reporte/gantt.py` |
| G3 Gantt plan contra real | `gantt.png` | plan y `git log` | `gantt.py` |
| G4 RACI | `raci.png` | `cronograma.json` (supuesto) | `gantt.py` |
| G5 Presupuesto por fase | `presupuesto_fases.png` | `supuestos/costo_beneficio.json` | `scripts/reporte/costo_beneficio.py` |
| G6 Flujo de caja con recuperación | `costo_beneficio.png` | idem | idem |
| G7 Tornado ±20 % del VPN | `tornado_vpn.png` | idem | idem |
| R1, R2, R3 Riesgo inherente, residual y Pareto | `matriz_riesgos.png`, `matriz_riesgos_residual.png`, `pareto_riesgos.png` | `datos/riesgos.json` | `scripts/reporte/riesgos.py` |
| P1–P4 Pirámide, cobertura, trazabilidad RF, defectos | `piramide_pruebas.png`, `cobertura.png`, `trazabilidad_rf.png`, `defectos.png` | `fuentes/resultados_pruebas.tsv`, `fuentes/cobertura.txt`, `datos/requerimientos.json`, `datos/casos_uso.json`, `datos/defectos.json` | `scripts/reporte/pruebas_graficas.py` |

Cambios en `src/` (solo exportación de diagramas, con su prueba en rojo primero): `DiagramaClases` sin título interno y
con líneas de miembro acotadas; `CatalogoDiagramasClases` divide cada paquete en grupos pequeños; `ExportadorDiagramas`
agrega la guarda UML a cada transición, el estado inicial negro y el pseudoestado final. Pruebas actualizadas:
`DiagramaClasesTests`, `ExportadorDiagramasTests` (23 correctas).

Verificación: `python3 scripts/reporte/verificar_diagramas.py` comprueba contra `src/` las clases, métodos, campos,
propiedades, endpoints, dependencias y textos de los 12 manifiestos, las clases de los diagramas de clases y las 10
transiciones del diagrama de estados (331 elementos, 0 faltantes); con un manifiesto falso sale con código 1. El
generador falla si encuentra un faltante.

## Fase 4 — Estructura de datos

Gráficas del banco reestiladas con el mismo estándar (`scripts/graficar.py`), leyendo los CSV existentes: no se volvió a
ejecutar el banco y `benchmark/resultados/resumen.md` quedó idéntico (`diff` sin diferencias).
