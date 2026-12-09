## Marco conceptual

La @tbl:glosario define, en orden alfabético, los términos del dominio logístico y del modelado que se usan en el
documento.

| Término | Definición |
|--------------|---------------------------------|
| Actor | Rol externo (persona o sistema) que interactúa con el sistema en un caso de uso. |
| Almacén de datos | En un DFD, depósito donde los datos permanecen entre procesos; en Gane-Sarson se dibuja como un rectángulo abierto con su identificador. |
| Árbol AVL | Árbol binario de búsqueda que conserva su altura logarítmica con rotaciones tras cada inserción o eliminación. |
| Asignación best-fit | Regla que elige, entre los vehículos donde cabe un pedido, el que queda con menor capacidad sobrante. |
| Auditoría | Registro de cada operación ejecutada (bitácora) con la posibilidad de deshacerla y rehacerla. |
| Balanceo de un DFD | Condición por la que los flujos que entran y salen de un proceso son los mismos en su nivel y en el nivel que lo descompone. |
| Bitácora | Lista cronológica de las operaciones ejecutadas, deshechas y rehechas, con su fecha. |
| Buffer de recepción | Cola en orden de llegada (FIFO) donde esperan los pedidos recién registrados. |
| Cardinalidad | Número de instancias de una entidad que pueden asociarse con una instancia de otra (1:1, 1:N o N:M). |
| Caso de uso | Secuencia de interacciones entre un actor y el sistema que produce un resultado de valor para el actor. |
| Clave primaria | Atributo o conjunto de atributos que identifica de forma única cada fila de una tabla. |
| Cola de prioridad | Estructura que entrega primero el elemento de mayor prioridad; se implementa con un montículo binario. |
| Diagrama de flujo de datos (DFD) | Modelo de los procesos de un sistema y de los datos que fluyen entre ellos, las entidades externas y los almacenes. |
| Diccionario de datos | Catálogo que define cada flujo, almacén, proceso y elemento de datos de un DFD. |
| Dijkstra | Algoritmo que calcula los caminos mínimos desde un nodo en un grafo con pesos no negativos. |
| Eliminación perezosa | Técnica que marca un elemento como inválido y lo descarta solo cuando llega al frente de la estructura. |
| Entidad externa | Persona u organización fuera del sistema que le envía o recibe datos. |
| Entrega fallida | Intento de entrega que no se concreta; el pedido vuelve a estar pendiente de carga con el motivo registrado. |
| Forma normal | Condición de diseño de una tabla relacional que elimina un tipo de redundancia (1FN, 2FN, 3FN). |
| Grafo ponderado | Conjunto de nodos unidos por aristas con un peso; aquí, la distancia en kilómetros de cada calle. |
| Guía | Identificador único de un paquete con el formato GUIA- seguido de 6 a 10 dígitos. |
| Historia de usuario | Descripción breve de un requisito desde el punto de vista de un rol, con sus criterios de aceptación. |
| Logística de última milla | Tramo final de la cadena de entrega, desde el último centro de distribución hasta el domicilio del destinatario. |
| Máquina de estados | Modelo de los estados por los que pasa un objeto y de las transiciones permitidas entre ellos. |
| Montículo binario | Árbol binario completo, guardado en un arreglo, en el que cada padre tiene mayor prioridad que sus hijos. |
| Normalización | Proceso de llevar un esquema relacional a formas normales sucesivas para eliminar redundancias y anomalías. |
| Pedido | Solicitud de envío de un cliente con uno o más paquetes; tiene folio, prioridad, fecha y estado. |
| Prioridad | Urgencia de un pedido: Express (se despacha primero) o Estándar. |
| Proceso (DFD) | Transformación de flujos de entrada en flujos de salida; en Gane-Sarson, un rectángulo redondeado numerado. |
| Requisito funcional | Función o servicio que el sistema debe proporcionar. |
| Requisito no funcional | Restricción o atributo de calidad del sistema (rendimiento, seguridad, mantenibilidad, etc.). |
| Ruta crítica | Secuencia de actividades sin holgura que determina la duración mínima de un proyecto. |
| Tabla hash | Estructura que asocia claves con valores mediante una función de dispersión; búsqueda en tiempo constante promedio. |
| Trazabilidad | Posibilidad de seguir un requisito hasta los modelos, el código y las pruebas que lo realizan. |
| UML | Lenguaje Unificado de Modelado: notación estándar del Object Management Group para modelar sistemas orientados a objetos. |

: Glosario de términos del dominio y del modelado. {#tbl:glosario}
