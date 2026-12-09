# Ejecución

## Modelado del negocio

El modelado del negocio contrasta el proceso actual (AS-IS) con el propuesto (TO-BE) mediante diagramas de actividades
UML con carriles, uno por actor (Object Management Group, 2017). La @fig:as-is presenta el proceso actual del caso
simulado.

![Proceso actual de envíos (AS-IS) con carriles por actor.](img/generadas/as_is.png){#fig:as-is nota="Notación UML 2.5: nodo inicial, acciones, decisión con guardas y nodo final. CASO SIMULADO. Elaboración propia con PlantUML (docs/amsi/diagramas/as_is.puml)."}

El proceso actual no tiene un carril de sistema: toda la información pasa por papel y por la memoria de las personas.
Las dos decisiones del proceso (qué es urgente y qué hacer con una entrega fallida) se toman sin datos, y la búsqueda de
una guía ocurre al final, cuando el cliente pregunta, recorriendo todas las hojas.

El proceso propuesto agrega el carril **Sistema**, cuyas acciones nombran el método del código que las realiza. Por su
tamaño se presenta en dos partes: la recepción y el despacho (@fig:to-be-recepcion) y la asignación de carga y el
reparto (@fig:to-be-reparto).

![Proceso propuesto (TO-BE), parte 1: recepción y despacho.](img/generadas/to_be_recepcion.png){#fig:to-be-recepcion nota="Las acciones del carril Sistema citan el método que las realiza; scripts/amsi/verificar_modelos.py comprueba que existen. Elaboración propia con PlantUML (docs/amsi/diagramas/to_be_recepcion.puml)."}

En la primera parte, la validación ocurre en el momento de la captura y el error se devuelve con el campo inválido; el
orden de salida deja de depender de la memoria, porque el montículo entrega siempre el pedido más urgente, y cada
despacho queda en la auditoría.

![Proceso propuesto (TO-BE), parte 2: asignación de carga y reparto.](img/generadas/to_be_reparto.png){#fig:to-be-reparto nota="Elaboración propia con PlantUML (docs/amsi/diagramas/to_be_reparto.puml)."}

En la segunda parte, la carga se asigna con la regla best-fit sin que un pedido menos urgente adelante a uno más
urgente, el recorrido se calcula con rutas mínimas y cada entrega, exitosa o fallida, queda registrada con su estado y,
si falla, con su motivo. La @tbl:mejoras resume las mejoras.

| Aspecto | AS-IS | TO-BE | Mecanismo del sistema |
|-------------|--------------|---------------------|---------------------------------------------|
| Registro de pedidos | Hoja de control en papel | Captura validada con folio y guías generadas | `ServicioRegistroPedidos.RegistrarManual` |
| Priorización | De memoria del despachador | Express primero; a igual prioridad, el más antiguo | Montículo binario (`ColaPrioridad`) |
| Búsqueda de guías | Hoja por hoja, tiempo lineal | Búsqueda exacta en tiempo constante promedio | Tabla hash y árbol AVL (`ServicioCatalogo`) |
| Asignación de carga | «A ojo», sin pesos | Best-fit con capacidades, sin adelantar | `ServicioAsignacionCarga.AsignarPendientes` |
| Rutas | Por costumbre | Ruta mínima y recorrido por vecino más cercano | Dijkstra (`ServicioRuteo`) |
| Entregas fallidas | Sin motivo registrado | Motivo registrado; el pedido vuelve a pendientes | `ServicioReparto.RegistrarEntregaFallida` |
| Errores | Irreversibles y sin rastro | Bitácora con deshacer y rehacer | Dos pilas (`ServicioAuditoria`) |

: Mejoras del proceso propuesto respecto del actual. {#tbl:mejoras}
