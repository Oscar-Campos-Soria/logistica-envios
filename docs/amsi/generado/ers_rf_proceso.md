<!-- Generado por scripts/amsi/tablas.py. No editar a mano. -->

| ID | Entradas | Proceso | Salidas |
|------|----------------|--------------------------|----------------|
| RF-01 | Cliente; peso (kg) y prioridad de cada paquete | Valida los datos, genera folio y guías, indexa las guías en el catálogo y encola el pedido en el buffer; si algo falla, revierte | Pedido Registrado en el buffer; folio y guías |
| RF-02 | Cantidad N y semilla | Genera clientes y pedidos con un generador pseudoaleatorio de semilla fija | N pedidos registrados, idénticos para la misma semilla |
| RF-03 | Tipo de buffer (estático o dinámico) y pedidos que llegan | Encola en orden de llegada; el estático rechaza al llenarse | Pedidos en orden FIFO o DesbordamientoException |
| RF-04 | Pedidos del buffer | Desencola cada pedido del buffer y lo inserta en el montículo con su clave de prioridad | Buffer vacío; pedidos EnColaDespacho |
| RF-05 | Cola de prioridad no vacía | Extrae la raíz del montículo (Express, más antiguo, folio menor) y la registra en la auditoría | Pedido Despachado, pendiente de carga |
| RF-06 | Folio | Marca el pedido como Cancelado (en el buffer o en la cola) y lo registra en la auditoría; la cola lo descarta al llegar al frente | Pedido Cancelado; operación reversible |
| RF-07 | Número de guía | Busca en la tabla hash y, para comparar, de forma secuencial | Paquete encontrado o ClaveNoEncontradaException; comparaciones de ambas búsquedas |
| RF-08 | Guía inicial y guía final (para el rango) | Recorre el árbol AVL en orden, completo o podado al rango | Guías ordenadas |
| RF-09 | Pendientes de carga, cola de despacho y flota | Toma el siguiente pedido por urgencia y lo carga en el vehículo en base con menor capacidad sobrante (best-fit), operación por operación en la auditoría | Asignaciones, rechazados por peso y motivo de detención |
| RF-10 | Nodo origen, nodo destino y opción de traza | Ejecuta Dijkstra con montículo (con caché por origen) y reconstruye el camino | Ruta (tramos, km, acumulado) o CaminoInexistenteException |
| RF-11 | Placa del vehículo | Ordena las paradas por vecino más cercano sobre rutas mínimas y regresa a la base | Recorrido con paradas, tramos y km totales |
| RF-12 | Placa; folio; motivo de la entrega fallida | Cambia el estado del vehículo y de sus pedidos según el evento, cada uno como operación reversible | Vehículo EnRuta o EnBase; pedidos Entregados o devueltos a Despachado |
| RF-13 | Operaciones ejecutadas; orden de deshacer o rehacer | Apila cada operación en la pila de deshacer y la anota en la bitácora; deshacer y rehacer mueven la cima entre las dos pilas | Estado restaurado o reaplicado; bitácora |
| RF-14 | Lote de paquetes, criterio y algoritmo | Ordena una copia del lote con el algoritmo y el comparador elegidos | Lote ordenado; comparaciones contadas |
| RF-15 | Estado actual y estado destino | Consulta la matriz de transiciones del dominio antes de cambiar el estado | Cambio de estado o TransicionEstadoInvalidaException |
| RF-16 | Opción --demo | Ejecuta un guion fijo que recorre todos los módulos con datos de semilla fija | Salida reproducible en la consola |
| RF-17 | Opción de menú Casos de borde | Provoca cada caso de borde sobre la estructura real y captura la excepción | Tipo de excepción, mensaje y estructura que la lanzó |
| RF-18 | Operación con traza activada | Registra cada paso del algoritmo sin asignar memoria cuando la traza está apagada | Lista de pasos (distancias, rotaciones, cubetas o intercambios) |
| RF-19 | Opción --exportar-diagramas y directorio | Lee los objetos y los tipos por reflexión y escribe archivos DOT | Diagramas DOT del documento |
| RF-20 | Petición GET /api/dashboard | Reúne los contadores de las estructuras de la sesión | Indicadores y ocupación de la flota en JSON |
| RF-21 | Acciones de la página Despacho | Ejecuta la operación en C# con la traza del montículo y la devuelve para animarla | Buffer, árbol y arreglo del montículo y pasos de la animación |
| RF-22 | Acciones de la página Auditoría | Ejecuta deshacer o rehacer y devuelve el contenido de las dos pilas y la bitácora | Pilas como cartas y bitácora |
| RF-23 | Origen y destino en el mapa | Ejecuta Dijkstra con traza en C# y devuelve cada estado intermedio | Mapa con la animación de distancias, visitados y cola |
| RF-24 | Acciones de la página Flota y reparto | Asigna, inicia o finaliza rutas y confirma entregas con los mismos servicios que la consola | Tarjetas de vehículos y recorrido en el mapa |
| RF-25 | Cualquier petición que lance una excepción | El manejador traduce la excepción a un código HTTP y un cuerpo ProblemDetails | 400, 404 o 409 con título, detalle, tipo y estructura |
| RF-26 | Semilla y tipo de buffer; peticiones simultáneas | Reinicia la sesión compartida y serializa las peticiones con un candado | Sesión precargada y estado consistente |
| RF-27 | Cliente y lista de paquetes (peso y prioridad) | Igual que RF-01 desde el formulario web, de forma atómica | Folio y guías (201 Created) o ProblemDetails 400 con el campo inválido |
| RF-28 | Filtros de estado, prioridad y texto; folio | Filtra la lista de pedidos y reúne el historial del pedido en la bitácora | Tabla filtrada y panel de detalle |
| RF-29 | Número de guía | Calienta y mide la búsqueda hash y la secuencial | Paquete, pedido y tiempos de ambas búsquedas en microsegundos |
| RF-30 | Nombre y nodo de domicilio; identificador | Valida y agrega, edita o elimina en la tabla hash y el arreglo de clientes | Cliente actualizado o ProblemDetails |
| RF-31 | Placa, capacidad y base; placa a eliminar | Valida y agrega o elimina en la flota compartida | Flota actualizada o ProblemDetails 409 si el vehículo tiene carga o está en ruta |

: Requisitos funcionales: entradas, proceso y salidas. {#tbl:ers-rf-proceso}
