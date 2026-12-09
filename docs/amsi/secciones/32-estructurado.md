## Modelado estructurado

Los procesos se modelan con diagramas de flujo de datos en la notación de Gane y Sarson (1979): procesos como
rectángulos redondeados con su número en la franja superior, almacenes como rectángulos abiertos por la derecha con su
identificador, entidades externas como rectángulos con sombra y flujos como flechas rotuladas. Los diagramas se dibujan
desde `scripts/amsi/dfd.py`, y `scripts/amsi/verificar_modelos.py` comprueba su balanceo entre niveles.

### Diagrama de contexto

El diagrama de contexto (nivel 0) representa todo el sistema como un solo proceso y muestra los 12 flujos que
intercambia con sus cinco entidades externas (@fig:dfd0).

![Diagrama de contexto (DFD de nivel 0) en notación Gane-Sarson.](img/generadas/dfd_contexto.png){#fig:dfd0 nota="Elaboración propia con matplotlib (scripts/amsi/dfd.py)."}

El cliente aporta el pedido y recibe la guía y la confirmación de la entrega; los operadores (recepcionista,
despachador y transportista) envían órdenes y reciben la información de su tarea, y el supervisor solicita la
asignación, deshace o rehace operaciones y recibe el reporte de auditoría. La frontera del sistema queda clara: la
empresa no modela al cliente ni a la red de calles, solo los datos que intercambia con ellos.

### DFD de nivel 1

El nivel 1 descompone el sistema en siete procesos y seis almacenes (@fig:dfd1). Para no cruzar todo el diagrama, el
cliente aparece dos veces (la segunda, marcada con un asterisco, es una entidad duplicada, como permite la notación).

![Diagrama de flujo de datos de nivel 1.](img/generadas/dfd_nivel1.png){#fig:dfd1 nota="1.0 Recepción, 2.0 Despacho priorizado, 3.0 Indexación de guías, 4.0 Asignación de carga, 5.0 Cálculo de rutas, 6.0 Reparto y 7.0 Auditoría; D1 a D6, almacenes. Elaboración propia con matplotlib (scripts/amsi/dfd.py)."}

El diagrama está **balanceado**: los 12 flujos con entidades externas son exactamente los del contexto, cada uno
atendido por el proceso que lo realiza (`verificar_modelos.py` lo comprueba). Se observa que la auditoría (7.0) recibe
una operación de los tres procesos que modifican el estado de un pedido (despacho, asignación y reparto), y que la flota
(D5) es el almacén que comparten la asignación y el reparto: ahí se encuentran las dos mitades del proceso.

### DFD de nivel 2

El nivel 2 descompone los dos procesos con más lógica. El despacho priorizado (2.0) se descompone en cuatro
subprocesos (@fig:dfd2-despacho).

![DFD de nivel 2 del proceso 2.0 Despacho priorizado.](img/generadas/dfd_nivel2_despacho.png){#fig:dfd2-despacho nota="La línea punteada es la frontera de 2.0; los flujos que la cruzan son los del nivel 1. Elaboración propia con matplotlib (scripts/amsi/dfd.py)."}

Los flujos que cruzan la frontera son los seis que el nivel 1 asigna a 2.0; la orden del despachador se descompone en
orden de despacho y orden de cancelación, lo que mantiene el balanceo. La cancelación (2.3) no saca el pedido de la
cola: solo lo marca, y la selección (2.2) descarta los pedidos marcados cuando llegan al frente (eliminación perezosa).

El cálculo de rutas (5.0) se descompone en cinco subprocesos con un almacén local, la caché de rutas (@fig:dfd2-rutas).

![DFD de nivel 2 del proceso 5.0 Cálculo de rutas.](img/generadas/dfd_nivel2_rutas.png){#fig:dfd2-rutas nota="D5.1 es un almacén local de 5.0 (lo usan solo sus subprocesos). Elaboración propia con matplotlib (scripts/amsi/dfd.py)."}

La caché (D5.1) guarda, por cada origen, el resultado completo de Dijkstra: una segunda ruta desde el mismo origen no
vuelve a ejecutar el algoritmo. La planificación del recorrido (5.5) reutiliza las rutas mínimas para ordenar las
paradas por el vecino más cercano.

### Diccionario de datos

El diccionario usa la notación clásica: `=` está compuesto de, `+` y, `{ }` repetición, `[ | ]` selección de una
alternativa, `( )` opcional y `** **` comentario (Yourdon, 1989). La @tbl:dd-flujos define los flujos principales.

| Flujo | Composición |
|-----------|-------------------------|
| pedido | `= id_cliente + {paquete}` ** al menos un paquete ** |
| paquete | `= peso_kg + prioridad` |
| folio y guías | `= folio + {numero_guia}` |
| pedido registrado | `= folio + id_cliente + fecha_registro + estado_pedido + {paquete_registrado}` |
| paquete registrado | `= numero_guia + peso_kg + codigo_postal + prioridad + id_cliente` |
| orden de despacho o cancelación | `= [ despachar \| cancelar + folio ]` |
| pedido más urgente | `= folio + prioridad + peso_total_kg + codigo_nodo` ** raíz del montículo ** |
| solicitud de asignación | `=` ** sin datos: asigna todos los pendientes ** |
| pedido cargado | `= folio + placa` |
| hoja de ruta | `= {tramo} + distancia_total_km` |
| tramo | `= codigo_nodo + codigo_nodo + distancia_km + acumulado_km` |
| entrega confirmada o fallida | `= folio + [ confirmada \| fallida + motivo ]` |
| operación | `= tipo_operacion + descripcion + fecha` ** se apila en deshacer ** |
| reporte de auditoría | `= {registro}` ** cada `registro = numero + fecha + tipo + descripcion` ** |

: Diccionario de datos: flujos. {#tbl:dd-flujos}

| Almacén | Contenido | Organización (estructura en memoria) |
|----------|------------------|-----------------------|
| D1 Buffer de recepción | = {pedido registrado} | FIFO: `ColaCircular` de 50 casillas o `ColaEnlazada` sin límite |
| D2 Cola de despacho | = {pedido registrado + clave_prioridad} | Montículo binario por (prioridad, fecha_registro, folio) |
| D3 Catálogo de guías | = {paquete registrado} | `TablaHash` y `ArbolAvl` por numero_guia |
| D4 Red logística | = {nodo} + {conexion_vial} | `GrafoPonderado` con lista de adyacencia |
| D5 Flota | = {vehiculo + {pedido cargado}} | `TablaHash` por placa y `ArregloDinamico` |
| D6 Bitácora e historial | = {registro} + pila_deshacer + pila_rehacer | `ArregloDinamico` y dos `Pila` |

: Diccionario de datos: almacenes. {#tbl:dd-almacenes}

| Proceso | Entradas | Salidas | Lógica |
|-----------|--------------|---------------|------------------|
| 1.0 Recepción | pedido | folio y guías, pedido registrado, paquetes | Valida, crea folio y guías, indexa y encola de forma atómica |
| 2.0 Despacho priorizado | pedido recibido, orden, raíz del montículo | pedido en cola, pedido más urgente, operación | Especificación 1 |
| 3.0 Indexación de guías | paquetes, consulta de guía | guía indexada, guía de rastreo | Inserta y busca en la tabla hash y el AVL |
| 4.0 Asignación de carga | siguiente por urgencia, capacidad, solicitud | pedido cargado, operación | Especificación 2, tabla y árbol de decisión |
| 5.0 Cálculo de rutas | calles, paradas | recorrido, hoja de ruta | Especificación 3 |
| 6.0 Reparto | carga del vehículo, recorrido, entrega | paradas, confirmación, operación | Cambia estados de vehículo y pedidos |
| 7.0 Auditoría | operación, deshacer o rehacer | registro, reporte | Apila, registra y revierte operaciones |

: Diccionario de datos: procesos. {#tbl:dd-procesos}

Los elementos de datos (@tbl:dd-elementos) toman su tipo, longitud y dominio de las validaciones reales del dominio;
`scripts/amsi/tablas.py` los extrae del código para que el diccionario no se desfase.

<!-- incluir: generado/diccionario_elementos.md -->

### Especificaciones de proceso

Las tres especificaciones siguientes describen en español estructurado la lógica de los procesos con más reglas; cada
una corresponde a métodos reales del código.

**Especificación 1. Despacho priorizado** (`ServicioDespacho.ProcesarRecepcion` y `DespacharSiguiente`):

```text
PROCESAR RECEPCIÓN
  MIENTRAS el buffer no esté vacío
    extraer el pedido del frente del buffer
    SI el pedido ya no está Registrado (se canceló en el buffer) ENTONCES
      descartarlo
    SI NO
      cambiar su estado a EnColaDespacho
      insertarlo en el montículo con la clave (prioridad, fecha de registro, folio)
DESPACHAR SIGUIENTE
  MIENTRAS el frente del montículo no esté EnColaDespacho      ** eliminación perezosa **
    extraerlo y descartarlo
  SI el montículo está vacío ENTONCES
    lanzar EstructuraVaciaException
  extraer la raíz, cambiar su estado a Despachado y agregarla a los pendientes de carga
  registrar la operación en la auditoría
```

**Especificación 2. Asignación best-fit sin adelantar** (`ServicioAsignacionCarga.AsignarPendientes`):

```text
MIENTRAS exista un pedido siguiente                       ** primero pendientes de carga, luego la cola **
  SI no hay vehículos en la flota ENTONCES
    detener con el motivo «sin vehículos»
  SI el peso del pedido excede la capacidad del vehículo más grande ENTONCES
    cancelarlo con la auditoría, anotarlo como rechazado y continuar con el siguiente
  elegir, entre los vehículos EN BASE donde el pedido cabe, el de menor capacidad disponible
  SI ningún vehículo en base tiene lugar ENTONCES
    detener: el pedido queda al frente para no ser adelantado
  ejecutar la operación «asignar a vehículo» con la auditoría
```

**Especificación 3. Cálculo de la ruta mínima** (`ServicioRuteo.CalcularRuta` y `Dijkstra.Calcular`):

```text
obtener el nodo de origen y el de destino               ** ClaveNoEncontradaException si no existen **
SI la caché tiene el resultado de Dijkstra del origen ENTONCES
  usarlo
SI NO
  poner todas las distancias en infinito y la del origen en 0
  insertar el origen en el montículo
  MIENTRAS el montículo no esté vacío
    extraer el vértice u de menor distancia
    SI u ya fue visitado o su entrada es obsoleta ENTONCES continuar
    marcar u como visitado
    PARA cada arista (u, v, peso)
      SI distancia(u) + peso < distancia(v) ENTONCES
        actualizar distancia(v) y predecesor(v); insertar v en el montículo
  guardar el resultado en la caché
SI la distancia del destino es infinita ENTONCES
  lanzar CaminoInexistenteException
reconstruir el camino con los predecesores y calcular los tramos y la distancia total
```

### Tabla y árbol de decisión de la asignación de carga

La regla de asignación combina cuatro condiciones. La @tbl:decision es su tabla de decisión, verificada contra
`ServicioAsignacionCarga` (los motivos de detención son los valores de `MotivoDetencion`).

| Condición / acción | R1 | R2 | R3 | R4 | R5 | R6 |
|----------------|:-:|:-:|:-:|:-:|:-:|:-:|
| ¿Hay un pedido siguiente? | No | Sí | Sí | Sí | Sí | Sí |
| ¿Hay vehículos en la flota? | — | No | Sí | Sí | Sí | Sí |
| ¿Su peso excede al vehículo más grande? | — | — | Sí | No | No | No |
| ¿Cabe en algún vehículo en base? | — | — | — | No | Sí | Sí |
| ¿El vehículo más ajustado está en ruta? | — | — | — | — | Sí | No |
| Terminar (cola vacía) | X | | | | | |
| Detener: sin vehículos | | X | | | | |
| Cancelar por peso y seguir | | | X | | | |
| Detener sin adelantar | | | | X | | |
| Ignorar el vehículo y elegir el siguiente más ajustado en base | | | | | X | |
| Asignar al vehículo best-fit | | | | | | X |

: Tabla de decisión de la asignación de carga. {#tbl:decision}

La condición «¿Hay pendientes de carga?» no cambia la acción, sino el origen del pedido: si hay pendientes (pedidos ya
despachados que esperan vehículo), se toman primero, porque salieron antes del montículo y eran los más urgentes. La
@fig:arbol-decision presenta la misma regla como árbol de decisión.

![Árbol de decisión de la asignación de carga.](img/generadas/arbol_decision.png){#fig:arbol-decision nota="Las hojas que terminan en «seguir con el siguiente» vuelven a evaluar el árbol desde la raíz con el siguiente pedido. Elaboración propia con Graphviz (docs/amsi/diagramas/arbol_decision.dot)."}

El árbol muestra que solo dos ramas continúan con otro pedido (la cancelación por peso y la asignación); las otras dos
detienen el proceso. La rama «detener sin adelantar» es la que garantiza que un pedido menos urgente nunca adelante a uno
más urgente, aunque cupiera en un vehículo.
