# Modelado UML

## Diagrama de casos de uso

La @fig:casos-uso muestra el límite del sistema, los actores de la @tbl:actores y los casos de uso principales. Cada
caso de uso se realiza **por consola y por web** sobre los mismos servicios: la consola los ofrece como opciones de sus
menús y la versión web como páginas que llaman a la API local. El actor «Expositor / evaluador» usa la demostración: la
guiada de la consola (`--demo`) y las páginas animadas de la web.

![Diagrama de casos de uso con el límite del sistema (consola y web local).](img/generadas/casos_uso.png){#fig:casos-uso width=16cm}

## Especificación de casos de uso

Las excepciones citadas en los flujos son las que lanza el código. En la web, el manejador de excepciones las traduce
a ProblemDetails (400 si un campo es inválido, 404 si no existe, 409 si choca con una regla de negocio o con el
estado de una estructura) y la página las muestra como aviso rojo con el tipo y la clase que la lanzó.

| Elemento | UC1 Registrar pedido |
|-------------|-----------------------------------------------------------|
| Actor | Recepcionista de almacén |
| Interfaz | Consola: Recepción y despacho > Registrar pedido manual. Web: Recepción y despacho > Generar (pedidos sintéticos, `POST /api/despacho/generar`) |
| Precondiciones | Existe el cliente; hay lugar en el buffer si es estático |
| Flujo principal | 1. El actor captura cliente, prioridad y paquetes. 2. El sistema valida cada dato y vuelve a preguntar si es inválido. 3. Registra las guías en la tabla hash y en el AVL del catálogo. 4. Recibe el pedido en el buffer en estado Registrado. 5. Muestra el folio asignado. |
| Flujos alternos y de excepción | 3a. Guía repetida: `ClaveDuplicadaException` y nada se modifica. 4a. Buffer estático lleno: `DesbordamientoException` (contrapresión) y las guías se retiran del catálogo. 2a. Peso fuera de rango o guía mal formada: `ArgumentOutOfRangeException` o `ArgumentException`. |
| Postcondiciones | El pedido está en el buffer y sus guías se encuentran en el catálogo |
| Requerimientos | RF-01, RF-02, RF-03 |

: Especificación del caso de uso UC1. {#tbl:uc1}

| Elemento | UC2 Procesar recepción y despachar |
|-------------|-----------------------------------------------------------|
| Actor | Despachador |
| Interfaz | Consola: Recepción y despacho > Procesar recepción, Despachar siguiente y Cancelar pedido. Web: Recepción y despacho (`POST /api/despacho/procesar`, `/despachar`, `/cancelar/{folio:long}`) |
| Precondiciones | Hay pedidos en el buffer (procesar) o en la cola de prioridad (despachar) |
| Flujo principal | 1. El actor procesa la recepción. 2. El sistema pasa cada pedido del buffer al montículo (EnColaDespacho). 3. El actor despacha. 4. El sistema descarta los cancelados del frente y desencola el más urgente (Express antes que Estándar; a igual prioridad, el más antiguo). 5. El pedido queda Despachado, pendiente de carga, y la operación se registra en la auditoría. |
| Flujos alternos y de excepción | 4a. Cola vacía: `EstructuraVaciaException` (en la web, 409). Extensión «Cancelar pedido»: el pedido se marca Cancelado y se descarta al llegar al frente (eliminación perezosa); folio inexistente: `ClaveNoEncontradaException` (404). |
| Postcondiciones | El pedido despachado espera vehículo; la operación se puede deshacer |
| Requerimientos | RF-04, RF-05, RF-06, RF-21 |

: Especificación del caso de uso UC2. {#tbl:uc2}

| Elemento | UC3 Asignar carga a la flota |
|-------------|-----------------------------------------------------------|
| Actor | Supervisor |
| Interfaz | Consola: Flota y carga > Asignar pedidos pendientes. Web: Flota y reparto > Asignar pendientes (`POST /api/flota/asignar`) |
| Precondiciones | Hay despachados pendientes de carga o pedidos en la cola |
| Flujo principal | 1. El actor pide la asignación. 2. El sistema toma el siguiente pedido (primero los pendientes de carga y luego la cola). 3. Elige el vehículo en base con menor capacidad sobrante donde cabe (best-fit). 4. Ejecuta por la auditoría la operación de asignar: despacha si viene de la cola, carga el vehículo y cambia el pedido a AsignadoAVehiculo. 5. Repite hasta vaciar la cola. 6. Muestra el resultado: asignaciones, rechazados y motivo de detención. |
| Flujos alternos y de excepción | 3a. No cabe ahora en ningún vehículo: se detiene (motivo `NoCabeEnNingunVehiculo`) sin adelantar al siguiente. 3b. Pesa más que el vehículo más grande: se cancela como rechazado y se continúa. 4a. Historial de auditoría lleno: `DesbordamientoException` interna; se detiene con el motivo `HistorialAuditoriaLleno`. 4b. Vehículo en ruta: `ReglaDeNegocioException`. |
| Postcondiciones | Los pedidos asignados están cargados; cada asignación se puede deshacer |
| Requerimientos | RF-09, RF-24 |

: Especificación del caso de uso UC3. {#tbl:uc3}

| Elemento | UC4 Calcular ruta y planificar recorrido |
|-------------|-----------------------------------------------------------|
| Actor | Supervisor o transportista |
| Interfaz | Consola: Red y rutas > Calcular ruta mínima y Planificar el recorrido. Web: Red y rutas (`POST /api/rutas/calcular`) y Flota y reparto > Ver recorrido (`GET /api/flota/{placa}/recorrido`) |
| Precondiciones | Los nodos existen en la red |
| Flujo principal | 1. El actor elige origen y destino. 2. El sistema ejecuta Dijkstra desde el origen (o reutiliza la caché si la red no cambió). 3. Reconstruye el camino recursivamente y arma la hoja de ruta con km y acumulado. 4. Opcionalmente muestra la traza (en la web, animada). Para un recorrido: ordena las paradas por vecino más cercano y regresa a la base. |
| Flujos alternos y de excepción | 2a. Nodo inexistente: `ClaveNoEncontradaException` (404). 3a. Destino inalcanzable (DOM-12): `CaminoInexistenteException` (409). En un recorrido, los destinos inalcanzables se reportan y no detienen el resto. |
| Postcondiciones | La ruta queda en la caché del origen |
| Requerimientos | RF-10, RF-11, RF-23 |

: Especificación del caso de uso UC4. {#tbl:uc4}

| Elemento | UC5 Salir a ruta y confirmar entrega |
|-------------|-----------------------------------------------------------|
| Actor | Transportista |
| Interfaz | Consola: Flota y carga > Iniciar ruta, Confirmar entrega, Entrega fallida y Finalizar ruta. Web: tarjetas de Flota y reparto (`POST /api/flota/{placa}/iniciar-ruta`, `/finalizar-ruta`, `POST /api/reparto/entregar/{folio:long}`, `/fallida/{folio:long}`) |
| Precondiciones | El vehículo está en base con carga asignada |
| Flujo principal | 1. El actor inicia la ruta. 2. El sistema planifica el recorrido (incluye UC4), pasa los pedidos a EnRuta y el vehículo a EnRuta. 3. En cada parada, el actor confirma la entrega (Entregado) o registra una entrega fallida con su motivo (el pedido vuelve al frente de pendientes de carga). 4. Sin pedidos a bordo, el actor finaliza la ruta y el vehículo regresa a su base. |
| Flujos alternos y de excepción | 1a. Vehículo sin carga o ya en ruta: `ReglaDeNegocioException` (409). 3a. Folio que no está en ningún vehículo: `ClaveNoEncontradaException` (404); pedido que no está EnRuta: `ReglaDeNegocioException`; motivo vacío: `ArgumentException` (400). 4a. Finalizar con pedidos a bordo: `ReglaDeNegocioException` (409). |
| Postcondiciones | Contadores de entregados y de entregas fallidas actualizados; cada paso se puede deshacer |
| Requerimientos | RF-12, RF-24 |

: Especificación del caso de uso UC5. {#tbl:uc5}

| Elemento | UC6 Deshacer / rehacer operación |
|-------------|-----------------------------------------------------------|
| Actor | Supervisor / auditor |
| Interfaz | Consola: Auditoría. Web: Auditoría (`POST /api/auditoria/deshacer`, `/rehacer`) |
| Precondiciones | Hay operaciones en la pila correspondiente |
| Flujo principal | 1. El actor elige deshacer. 2. El sistema desapila la cima de deshacer, la revierte, la apila en rehacer y lo anota en la bitácora. 3. Para rehacer, el proceso inverso vuelve a ejecutar la operación. 4. Una operación nueva vacía la pila de rehacer. |
| Flujos alternos y de excepción | 2a. Pila vacía: `EstructuraVaciaException` («No hay operaciones que deshacer.», 409 en la web). 2b. El estado cambió desde la operación (por ejemplo, el pedido ya se descargó): `ReglaDeNegocioException` y la operación sigue en la cima. |
| Postcondiciones | El estado del sistema y la bitácora reflejan la reversión |
| Requerimientos | RF-13, RF-22 |

: Especificación del caso de uso UC6. {#tbl:uc6}

## Diagramas de clases generados por reflexión

Los diagramas de clases no se dibujaron a mano: los genera la opción oculta `--exportar-diagramas` de la consola
(`src/Logistica.Consola/Diagramas/DiagramaClases.cs`) leyendo por reflexión los ensamblados compilados. De cada tipo
toma el estereotipo, los atributos clave (propiedades públicas y campos), los métodos públicos (con un límite y una línea
«… (+n más)») y las relaciones. La herencia y la realización se dibujan con triángulo hueco. La composición (rombo
relleno) se infiere de campos de tipo valor, de nodos enlazados o de colecciones, y la agregación (rombo hueco) de
referencias a otras clases. La dependencia «usa» se infiere de las firmas de los métodos, incluidas las lambdas que
genera el compilador. La capa web se carga en un contexto de carga propio (`CargadorEnsambladoWeb`), así que la consola
no depende de ella. Para que se lean, Estructuras, Servicios y Web se dividieron en dos diagramas cada uno
(@fig:clases-lineales a @fig:clases-web-dtos). Las pruebas `DiagramaClasesTests` verifican el formato y las relaciones
clave.

![Estructuras: contratos y estructuras lineales.](img/generadas/clases_estructuras_lineales.png){#fig:clases-lineales width=16cm}

![Estructuras: tabla hash, árboles y grafo (incluye los nodos internos).](img/generadas/clases_estructuras_no_lineales.png){#fig:clases-no-lineales width=16cm}

![Jerarquía de excepciones de estructuras y de dominio.](img/generadas/clases_excepciones.png){#fig:clases-excepciones width=8cm}

![Dominio: entidades, enumeraciones y máquina de estados.](img/generadas/clases_dominio.png){#fig:clases-dominio width=16cm}

![Servicios: recepción, despacho y auditoría.](img/generadas/clases_servicios_despacho.png){#fig:clases-servicios-despacho width=16cm}

![Servicios: ruteo, carga y reparto.](img/generadas/clases_servicios_flota.png){#fig:clases-servicios-flota width=16cm}

![Capa web: endpoints, sesión compartida y disposición del mapa.](img/generadas/clases_web.png){#fig:clases-web width=16cm}

![Capa web: DTOs principales; solo contienen arreglos, nunca las estructuras propias.](img/generadas/clases_web_dtos.png){#fig:clases-web-dtos width=16cm}

## Diagramas de paquetes y de estados

El diagrama de paquetes coincide con el de arquitectura de la @fig:arquitectura, que se genera desde los archivos
`.csproj` y ahora muestra los siete proyectos, incluido `Logistica.Web`. Los diagramas de estados del pedido y del
vehículo son los de la @fig:estados-pedido y la @fig:estados-vehiculo.

## Diagrama de secuencia: Asignar carga a la flota

La @fig:secuencia-consola sigue los métodos reales del caso UC3 desde la consola. `ServicioAsignacionCarga.AsignarPendientes`
consulta el siguiente pedido (primero los pendientes de carga) y elige el vehículo con `MejorAjuste`. Después ejecuta
por la auditoría una `OperacionAsignarAVehiculo`, que despacha (`DespacharParaCarga`), carga el vehículo y cambia el
estado del pedido. Al final, la auditoría apila el registro, vacía rehacer y escribe la bitácora. Si el siguiente pedido
no cabe, el ciclo se detiene sin dejar pasar al siguiente.

![Secuencia del caso Asignar carga desde la consola.](img/generadas/secuencia_asignar_carga.png){#fig:secuencia-consola width=16cm}

La @fig:secuencia-web muestra el mismo caso desde la versión web. El navegador llama a `POST /api/flota/asignar`; el
endpoint delega en `SesionDemo.EjecutarAsync`, que toma el candado (`SemaphoreSlim`) y ejecuta la misma asignación
sobre los servicios. Luego convierte el resultado a DTO con `ConvertidorRed.Asignacion` y libera el candado en el
`finally`. La respuesta JSON vuelve al navegador, que redibuja las tarjetas y el recorrido.

![Secuencia del caso Asignar carga desde la versión web.](img/generadas/secuencia_asignar_carga_web.png){#fig:secuencia-web width=16cm}

## Interfaz web

<!-- incluir: generado/capturas.md -->

## Principios SOLID

| Principio | Ejemplo real | Archivo y clase |
|---------------|------------------------------------------|----------------------------------------|
| Responsabilidad única | Los datos de la red (nodos, calles, versión) están separados del cálculo de rutas y su caché | `src/Logistica.Servicios/Ruteo/RedLogistica.cs` (`RedLogistica`) y `ServicioRuteo.cs` (`ServicioRuteo`) |
| Abierto/cerrado | Cada operación deshacible implementa `IOperacionRevertible`; el reparto agregó cuatro operaciones nuevas sin cambiar `Ejecutar`, `Deshacer` ni `Rehacer` de `ServicioAuditoria` (el commit `ad7a8ed` solo le añadió `VaciarHistorial`, una función nueva) | `src/Logistica.Servicios/Auditoria/IOperacionRevertible.cs` y `src/Logistica.Servicios/Reparto/OperacionIniciarRuta.cs` |
| Sustitución de Liskov | Las tres implementaciones de `IDiccionario` pasan la misma batería de contrato, y los dos buffers se intercambian en `ServicioDespacho` sin cambiar su código | `tests/Logistica.Tests/Estructuras/DiccionarioContratoTests.cs` y `src/Logistica.Servicios/Despacho/IBufferRecepcion.cs` |
| Segregación de interfaces | La red expone `IGrafoLectura<T>` (solo consultas) en lugar del grafo modificable `IGrafo<T>` | `src/Logistica.Estructuras/Contratos/IGrafoLectura.cs` y `RedLogistica.Grafo` |
| Inversión de dependencias | Los servicios reciben el reloj (`IReloj`) y el buffer (`IBufferRecepcion<T>`) por constructor; las pruebas usan un reloj fijo | `src/Logistica.Servicios/Comun/IReloj.cs` y `src/Logistica.Servicios/Composicion/SistemaLogistica.cs` |

: Un ejemplo real del código por cada principio SOLID. {#tbl:solid}
