## Modelado orientado a objetos

Los diagramas de esta sección siguen UML 2.5 (Object Management Group, 2017) y se generan con PlantUML desde
`docs/amsi/diagramas/*.puml`, con un estilo común (`estilo.iuml`). Los diagramas de casos de uso y de estados del pedido
se derivan de los datos y del código (`scripts/amsi/uml.py`); los demás se escriben a mano y `verificar_modelos.py`
comprueba cada nombre contra el código.

### Casos de uso

El diagrama general muestra los cinco actores y los casos de uso principales de cada subsistema (@fig:cu-general).

![Diagrama general de casos de uso.](img/generadas/cu_general.png){#fig:cu-general nota="Solo los casos principales; los incluidos y extendidos se ven en el diagrama de cada subsistema. Fuente: docs/reporte/datos/casos_uso.json. Elaboración propia con PlantUML (docs/amsi/diagramas/cu_general.puml)."}

Cada actor trabaja sobre todo en un subsistema: el recepcionista y el despachador en el almacén, el transportista en el
reparto y el supervisor en la administración, aunque este también asigna la carga y calcula rutas. El caso «Calcular ruta
mínima» es el único compartido por dos actores.

Los diagramas por subsistema agregan las relaciones «include» y «extend», que corresponden a llamadas reales del código:
por ejemplo, registrar un pedido incluye indexar sus guías porque `ServicioRegistroPedidos.Registrar` llama a
`ServicioCatalogo.Registrar` (@fig:cu-almacen, @fig:cu-ruteo y @fig:cu-admin).

![Casos de uso del subsistema de almacén y despacho.](img/generadas/cu_almacen.png){#fig:cu-almacen nota="Fuente: docs/reporte/datos/casos_uso.json. Elaboración propia con PlantUML (docs/amsi/diagramas/cu_almacen.puml)."}

En el almacén, despachar y cancelar incluyen el registro en la auditoría, y la cancelación extiende el procesamiento de
la recepción: un pedido cancelado en el buffer no entra a la cola al procesarse.

![Casos de uso del subsistema de ruteo y reparto.](img/generadas/cu_ruteo.png){#fig:cu-ruteo nota="Fuente: docs/reporte/datos/casos_uso.json. Elaboración propia con PlantUML (docs/amsi/diagramas/cu_ruteo.puml)."}

En el ruteo, salir a ruta incluye planificar el recorrido, que a su vez incluye calcular rutas mínimas; registrar una
entrega fallida extiende la confirmación de la entrega.

![Casos de uso del subsistema de administración.](img/generadas/cu_admin.png){#fig:cu-admin nota="Fuente: docs/reporte/datos/casos_uso.json. Elaboración propia con PlantUML (docs/amsi/diagramas/cu_admin.puml)."}

En la administración, rehacer extiende deshacer (solo se puede rehacer lo que se deshizo) y las altas y bajas de
clientes y vehículos no pasan por la auditoría porque son catálogos.

**Especificación de los casos principales.** Las tablas siguientes especifican los seis casos principales; las
excepciones son las que lanza el código, y en la web el manejador las traduce a ProblemDetails con el código HTTP
indicado.

| Elemento | UC1 Registrar pedido |
|----------------|---------------------------------|
| Actor | Recepcionista de almacén |
| Precondiciones | El cliente existe; hay lugar en el buffer de recepción. |
| Flujo principal | 1. El actor elige el cliente y captura los paquetes (peso y prioridad). 2. El sistema valida cada paquete. 3. Genera el folio y las guías. 4. Indexa las guías en el catálogo. 5. Encola el pedido en el buffer. 6. Muestra el folio y las guías. |
| Flujos alternos | 2a. El actor agrega o quita paquetes antes de enviar. |
| Excepciones | Peso fuera de 0.1 a 1000 kg: `ArgumentOutOfRangeException` (HTTP 400 con el campo). Cliente inexistente: `ClaveNoEncontradaException` (404). Guía repetida: `ClaveDuplicadaException`. Buffer estático lleno: `DesbordamientoException` (409); las guías indexadas se eliminan. |
| Postcondiciones | El pedido queda Registrado en el buffer y sus guías en el catálogo. |
| Requisitos | RF-01, RF-25, RF-27 |

: Especificación del caso de uso UC1 Registrar pedido. {#tbl:uc1}

| Elemento | UC2b Despachar pedido |
|----------------|---------------------------------|
| Actor | Despachador |
| Precondiciones | La cola de despacho tiene al menos un pedido EnColaDespacho. |
| Flujo principal | 1. El actor solicita despachar. 2. El sistema descarta del frente los pedidos cancelados. 3. Extrae la raíz del montículo. 4. Cambia su estado a Despachado y lo deja pendiente de carga. 5. Registra la operación en la auditoría. 6. Muestra el pedido y la traza del montículo. |
| Flujos alternos | 6a. El actor deshace el despacho: el pedido vuelve a la cola. |
| Excepciones | Cola vacía: `EstructuraVaciaException` (409). |
| Postcondiciones | El pedido queda Despachado, pendiente de carga, y la operación en la pila de deshacer. |
| Requisitos | RF-05, RF-13, RF-15 |

: Especificación del caso de uso UC2b Despachar pedido. {#tbl:uc2b}

| Elemento | UC2c Cancelar pedido |
|----------------|------------------------------------|
| Actor | Despachador |
| Precondiciones | El pedido está en el buffer, en la cola o pendiente de carga. |
| Flujo principal | 1. El actor indica el folio. 2. El sistema localiza el pedido. 3. Lo marca como Cancelado (si estaba pendiente de carga, pasa por EnColaDespacho, dos transiciones válidas). 4. Registra la operación. |
| Flujos alternos | 3a. Si está en la cola, se descarta al llegar al frente (eliminación perezosa). |
| Excepciones | Folio inexistente o ya cancelado: `ClaveNoEncontradaException` (404). Transición no permitida: `TransicionEstadoInvalidaException` (409). |
| Postcondiciones | El pedido queda Cancelado; la cancelación puede deshacerse. |
| Requisitos | RF-06, RF-13, RF-15 |

: Especificación del caso de uso UC2c Cancelar pedido. {#tbl:uc2c}

| Elemento | UC3 Asignar carga a la flota |
|----------------|---------------------------------|
| Actor | Supervisor / auditor |
| Precondiciones | Hay pedidos pendientes de carga o en la cola, y vehículos en la flota. |
| Flujo principal | 1. El actor solicita la asignación. 2. El sistema toma el siguiente pedido (primero los pendientes de carga). 3. Elige el vehículo en base con menor capacidad sobrante donde cabe. 4. Lo carga con una operación de la auditoría. 5. Repite hasta vaciar la cola. 6. Muestra las asignaciones y el motivo de detención. |
| Flujos alternos | 3a. Si el pedido pesa más que el vehículo más grande, se cancela y se sigue con el siguiente. 3b. Si no cabe ahora en ningún vehículo en base, se detiene sin adelantar. |
| Excepciones | Historial de auditoría lleno: se detiene con ese motivo (`DesbordamientoException` capturada). |
| Postcondiciones | Los pedidos asignados quedan AsignadoAVehiculo y cargados en su vehículo. |
| Requisitos | RF-09, RF-24 |

: Especificación del caso de uso UC3 Asignar carga a la flota. {#tbl:uc3}

| Elemento | UC4 Calcular ruta mínima |
|----------------|---------------------------------|
| Actor | Supervisor / auditor; transportista |
| Precondiciones | Los nodos de origen y destino existen en la red. |
| Flujo principal | 1. El actor elige origen y destino. 2. El sistema consulta la caché del origen. 3. Si no hay resultado, ejecuta Dijkstra con montículo. 4. Reconstruye el camino. 5. Muestra los tramos, la distancia total y la traza animada. |
| Flujos alternos | 2a. Con resultado en la caché, no recalcula. |
| Excepciones | Nodo inexistente: `ClaveNoEncontradaException` (404). Destino inalcanzable: `CaminoInexistenteException` (409). |
| Postcondiciones | Ninguna modificación del estado (consulta). |
| Requisitos | RF-10, RF-18, RF-23 |

: Especificación del caso de uso UC4 Calcular ruta mínima. {#tbl:uc4}

| Elemento | UC5b Confirmar entrega |
|----------------|---------------------------------|
| Actor | Transportista |
| Precondiciones | El vehículo está en ruta y el pedido va a bordo. |
| Flujo principal | 1. El actor indica el folio entregado. 2. El sistema descarga el pedido del vehículo. 3. Cambia su estado a Entregado. 4. Registra la operación. |
| Flujos alternos | 1a. La entrega falla: el actor registra el motivo y el pedido vuelve a Despachado, pendiente de carga (UC5c). |
| Excepciones | Pedido no encontrado: `ClaveNoEncontradaException` (404). Vehículo no en ruta o pedido no a bordo: `ReglaDeNegocioException` (409). Historial lleno: `DesbordamientoException` (409). |
| Postcondiciones | El pedido queda Entregado; al terminar las paradas el vehículo puede finalizar la ruta. |
| Requisitos | RF-12, RF-15 |

: Especificación del caso de uso UC5b Confirmar entrega. {#tbl:uc5b}

### Diagrama de clases del dominio

El diagrama de clases del dominio presenta las entidades con sus atributos, operaciones clave y multiplicidades
(@fig:clases-dominio). Cada atributo y operación es una propiedad o un método real de `src/Logistica.Dominio`.

![Diagrama de clases del dominio.](img/generadas/clases_dominio.png){#fig:clases-dominio nota="Composición (rombo lleno): un pedido contiene sus paquetes; agregación (rombo vacío): un vehículo carga pedidos que existen sin él. Elaboración propia con PlantUML (docs/amsi/diagramas/clases_dominio.puml)."}

El pedido es la clase central: se compone de sus paquetes (si el pedido desaparece, sus paquetes también) y se agrega a
un vehículo solo mientras está cargado. Sus cambios de estado se validan contra la matriz de `TransicionesPedido`, y su
orden en el despacho lo da `ClavePrioridadDespacho`, un registro inmutable que compara prioridad, fecha y folio.

### Diagramas de clases de diseño

Los diagramas de diseño se generan por reflexión sobre los ensamblados compilados (`--exportar-diagramas` de la
consola), de modo que siempre coinciden con el código. Se presentan los de los paquetes centrales del modelo, empezando
por las colas (@fig:clases-lineales).

![Clases de diseño: colas del paquete de estructuras.](img/reutilizadas/clases_estructuras_lineales.png){#fig:clases-lineales nota="Realización: línea punteada con triángulo vacío. Elaboración propia, generado por reflexión sobre los ensamblados compilados (src/Logistica.Consola/Diagramas)."}

Las colas implementan contratos propios (`ICola`, `IColaPrioridad`): el buffer depende de la interfaz y no de la clase,
lo que permite elegir entre la cola circular y la enlazada al arrancar. Los árboles de búsqueda siguen el mismo principio
(@fig:clases-arboles).

![Clases de diseño: árboles de búsqueda.](img/reutilizadas/clases_estructuras_arboles.png){#fig:clases-arboles nota="Composición: rombo lleno del árbol a su nodo raíz. Elaboración propia, generado por reflexión sobre los ensamblados compilados (src/Logistica.Consola/Diagramas)."}

El AVL y el ABB de comparación realizan el mismo contrato de diccionario (`IDiccionario`), lo que permite medirlos con
las mismas pruebas. La red de calles se modela con un grafo ponderado (@fig:clases-grafo).

![Clases de diseño: grafo ponderado.](img/reutilizadas/clases_estructuras_grafo.png){#fig:clases-grafo nota="Elaboración propia, generado por reflexión sobre los ensamblados compilados (src/Logistica.Consola/Diagramas)."}

El grafo expone una interfaz de solo lectura (`IGrafoLectura`) a los servicios, para que el ruteo no pueda modificar la
red. Sobre estas estructuras se construyen los servicios de recepción y despacho (@fig:clases-despacho).

![Clases de diseño: servicios de recepción y despacho.](img/reutilizadas/clases_servicios_despacho.png){#fig:clases-despacho nota="Agregación: rombo vacío; el servicio recibe sus colaboradores en el constructor. Elaboración propia, generado por reflexión sobre los ensamblados compilados (src/Logistica.Consola/Diagramas)."}

`ServicioDespacho` depende de la interfaz `IBufferRecepcion`, no de una de sus dos realizaciones, y del reloj `IReloj`,
que las pruebas sustituyen por uno fijo (`RelojFijo`); `ServicioRegistroPedidos` le entrega cada pedido nuevo
(`RecibirPedido`), que entra al buffer. La flota y la
asignación de carga completan los servicios (@fig:clases-carga).

![Clases de diseño: servicios de flota y asignación de carga.](img/reutilizadas/clases_servicios_carga.png){#fig:clases-carga nota="Elaboración propia, generado por reflexión sobre los ensamblados compilados (src/Logistica.Consola/Diagramas)."}

Los servicios del despacho y de la carga colaboran con la auditoría mediante operaciones revertibles
(`IOperacionRevertible`): cada operación sabe ejecutarse y revertirse, lo que implementa el patrón comando. Por último, la
capa web reúne todos los servicios en una sesión (@fig:clases-web).

![Clases de diseño: capa web, sesión compartida.](img/reutilizadas/clases_web.png){#fig:clases-web nota="Elaboración propia, generado por reflexión sobre Logistica.Web.dll (src/Logistica.Consola/Diagramas)."}

En la web, todos los grupos de endpoints usan una sola `SesionDemo`, que serializa las peticiones con un candado.

### Diagramas de secuencia

Los diagramas de secuencia muestran el intercambio de mensajes con los nombres reales de los métodos. Los que tienen
muchos participantes se presentan en dos partes unidas por un fragmento «ref». El registro de un pedido desde la web
empieza en la @fig:sec-registrar-web.

![Secuencia de registrar pedido, parte 1: de la web al servicio de registro.](img/generadas/secuencia_registrar_web.png){#fig:sec-registrar-web nota="El fragmento critical indica la sección protegida por el candado de SesionDemo. Elaboración propia con PlantUML (docs/amsi/diagramas/secuencia_registrar_web.puml)."}

La parte web solo traduce la petición y la ejecuta dentro de la sección crítica; la lógica está en el servicio de
registro, que detalla la @fig:sec-registrar-servicio.

![Secuencia de registrar pedido, parte 2: catálogo y buffer.](img/generadas/secuencia_registrar_servicio.png){#fig:sec-registrar-servicio nota="El fragmento alt muestra la compensación cuando el buffer está lleno. Elaboración propia con PlantUML (docs/amsi/diagramas/secuencia_registrar_servicio.puml)."}

El registro es atómico: si el buffer está lleno, las guías ya indexadas se eliminan del catálogo y la excepción se
propaga, de modo que no queda un pedido a medias. El despacho del pedido más urgente sigue otro camino
(@fig:sec-despachar).

![Secuencia de despachar el pedido más urgente.](img/generadas/secuencia_despachar.png){#fig:sec-despachar nota="Elaboración propia con PlantUML (docs/amsi/diagramas/secuencia_despachar.puml)."}

El despacho no llama directamente al servicio: crea una operación y la ejecuta la auditoría, que la registra en la
bitácora y en la pila de deshacer; así cualquier despacho puede revertirse. La asignación de carga usa el mismo patrón
(@fig:sec-asignar).

![Secuencia de asignar la carga a la flota.](img/generadas/secuencia_asignar.png){#fig:sec-asignar nota="El fragmento break detiene la asignación cuando el pedido no cabe, para no adelantarlo. Elaboración propia con PlantUML (docs/amsi/diagramas/secuencia_asignar.puml)."}

La asignación repite el patrón por cada pedido y se detiene con el fragmento «break» en cuanto un pedido no cabe, que es
la regla de no adelantar de la sección 3.3. El cálculo de la ruta mínima empieza en la web (@fig:sec-ruta-web).

![Secuencia de calcular la ruta mínima, parte 1: de la web al servicio de ruteo.](img/generadas/secuencia_ruta_web.png){#fig:sec-ruta-web nota="Elaboración propia con PlantUML (docs/amsi/diagramas/secuencia_ruta_web.puml)."}

Si el destino no es alcanzable, la excepción de camino inexistente se convierte en un error 409 con ProblemDetails; si
hay camino, la web devuelve la ruta con su traza. El cálculo dentro del servicio se detalla en la @fig:sec-ruta-servicio.

![Secuencia de calcular la ruta mínima, parte 2: caché y Dijkstra.](img/generadas/secuencia_ruta_servicio.png){#fig:sec-ruta-servicio nota="Elaboración propia con PlantUML (docs/amsi/diagramas/secuencia_ruta_servicio.puml)."}

El servicio solo ejecuta Dijkstra si la caché no tiene el resultado del origen; después consulta el camino y la
distancia en el resultado, guardado o nuevo.

### Diagrama de actividades del ciclo de vida del pedido

La @fig:act-pedido sigue un pedido de su registro a su entrega, con el estado en que queda después de cada acción.

![Diagrama de actividades del ciclo de vida del pedido.](img/generadas/actividades_pedido.png){#fig:act-pedido nota="Entre corchetes, el estado de EstadoPedido; verificar_modelos.py comprueba que existen. Elaboración propia con PlantUML (docs/amsi/diagramas/actividades_pedido.puml)."}

El ciclo tiene un solo bucle: una entrega fallida devuelve el pedido a Despachado, de donde vuelve a cargarse. La
cancelación solo es posible antes de la carga.

### Diagramas de estados

El diagrama de estados del pedido (@fig:estados-pedido) se genera desde la matriz de transiciones del dominio: tiene
siete estados y diez transiciones, cada una con su evento y su guarda.

![Diagrama de estados del pedido.](img/generadas/estados_pedido.png){#fig:estados-pedido nota="Rótulo de cada transición: evento [guarda]. Generado desde TransicionesPedido.cs (scripts/amsi/uml.py)."}

Entregado y Cancelado son estados finales. Tres transiciones regresan a un estado anterior: deshacer el despacho,
deshacer la asignación y la entrega fallida; por eso el diagrama no es un camino lineal, y la matriz las autoriza de forma
explícita. El vehículo tiene solo dos estados (@fig:estados-vehiculo).

![Diagrama de estados del vehículo.](img/generadas/estados_vehiculo.png){#fig:estados-vehiculo nota="Elaboración propia con PlantUML (docs/amsi/diagramas/estados_vehiculo.puml)."}

Un vehículo solo acepta carga en su base y solo puede finalizar la ruta cuando ya no lleva pedidos, lo que obliga a
confirmar o registrar como fallida cada entrega.

### Diagramas de paquetes y de componentes

El diagrama de paquetes (@fig:paquetes) muestra los seis proyectos de `src/` con sus espacios de nombres y sus
dependencias «import».

![Diagrama de paquetes de los proyectos del sistema.](img/generadas/paquetes.png){#fig:paquetes nota="Generado desde las carpetas y los archivos .csproj (scripts/amsi/uml.py)."}

Las dependencias van en un solo sentido, de las interfaces hacia las estructuras, sin ciclos. El diagrama de componentes
(@fig:componentes) agrega las interfaces provistas y requeridas de cada proyecto.

![Diagrama de componentes con interfaces provistas y requeridas.](img/generadas/componentes.png){#fig:componentes nota="Círculo: interfaz provista; flecha punteada: dependencia «use» o interfaz requerida. Se omite Logistica.Tests, que depende de los seis proyectos. Elaboración propia con PlantUML (docs/amsi/diagramas/componentes.puml)."}

Las estructuras proveen los contratos de las colecciones propias; los servicios proveen las interfaces de su dominio
(buffer, operación revertible y reloj) y requieren la vista de solo lectura del grafo; la consola y la web solo dependen
de los servicios.

### Diagrama de despliegue

Todo el sistema se ejecuta en el equipo del usuario (@fig:despliegue).

![Diagrama de despliegue.](img/generadas/despliegue.png){#fig:despliegue nota="Elaboración propia con PlantUML (docs/amsi/diagramas/despliegue.puml)."}

El navegador se comunica con Kestrel por HTTP en la interfaz de bucle local; los ensamblados de la web, los servicios,
el dominio y las estructuras se cargan en el mismo proceso, y el estado vive en la memoria de la sesión. La consola es
una alternativa que usa los mismos servicios sin servidor web.
