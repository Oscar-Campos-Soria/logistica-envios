# Matriz de riesgos

Se identificaron 13 riesgos reales del proyecto: técnicos, de calidad, de proyecto y legales, incluido el de la
concurrencia en la sesión web compartida<!-- fuente: docs/reporte/datos/riesgos.json -->. Para cada uno se estimaron la
probabilidad (P) y el impacto (I) en una escala de 1 a 5; el nivel es P × I y se clasifica con un semáforo: bajo de 1 a
6, medio de 8 a 12 y alto de 15 a 25. La estrategia es una de cuatro: evitar, mitigar, transferir o aceptar. Cuando el
riesgo ya se mitigó, la columna de evidencia cita la prueba, el archivo o el commit que lo demuestra; las citas las
comprueba `scripts/reporte/verificar_trazabilidad.py` y el generador se detiene si alguna no existe.

<!-- incluir: generado/riesgos.md -->

La @tbl:riesgos-respuesta detalla la respuesta a cada riesgo y la @fig:matriz-riesgos ubica cada riesgo en el mapa de calor según su nivel inicial. Tres riesgos empiezan en nivel
alto: el desbordamiento de la pila de llamadas (R02), un solo integrante para los dos roles (R06) y el plazo corto
(R07)<!-- fuente: salida de scripts/reporte/riesgos.py -->. El primero se redujo a nivel bajo con evidencia en pruebas.
Los dos de proyecto bajan a nivel medio, pero no desaparecen: dependen de la persona y del calendario, no del código.

![Mapa de calor de los riesgos por probabilidad e impacto iniciales.](img/generadas/matriz_riesgos.png){#fig:matriz-riesgos width=11cm}

## Riesgos que siguen abiertos

- **R08, respaldo remoto.** El repositorio tiene configurado el remoto de GitHub (`origin`), pero la rama `main` aún no
  se ha publicado en él; hasta hacer *push*, todo el código está en un solo equipo. Por eso su riesgo residual sigue en
  nivel medio.
- **R06 y R07, proyecto.** La carga de los dos roles y el plazo se aceptan con el riesgo residual indicado; la
  automatización (CI, verificadores y generador del documento) reduce el trabajo manual, pero no lo elimina.

## Concurrencia en la sesión web compartida (R13)

La versión web mantiene una sola sesión de demostración en memoria que comparten todas las peticiones. Dos peticiones
simultáneas sobre las mismas estructuras (por ejemplo, dos despachos) podrían desencolar el mismo pedido o dejar
contadores incoherentes. La mitigación es un `SemaphoreSlim(1, 1)` en `SesionDemo`: cada petición ejecuta su operación
completa antes de que entre la siguiente. La evidencia es doble. La prueba
`Despachar_VeintePeticionesConcurrentes_NoCorrompenElEstado` lanza 20 despachos simultáneos y comprueba que los 20
folios son distintos y que los contadores cuadran. Además, al quitar el candado (mutación 8 de
`docs/reporte/fuentes/mutaciones.md`) la prueba falla con `TransicionEstadoInvalidaException`: «El pedido 9 no puede
pasar de Despachado a Despachado»<!-- fuente: docs/reporte/fuentes/mutaciones.md -->.
