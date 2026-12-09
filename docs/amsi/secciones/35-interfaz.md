## Diseño de la interfaz

La web es una aplicación de una sola página con un menú lateral siempre visible y siete páginas, que se eligen con la
ruta después del símbolo `#`. La @fig:navegacion es su mapa de navegación, generado desde las rutas de
`src/Logistica.Web/wwwroot/js/app.js`.

![Mapa de navegación de la versión web.](img/generadas/mapa_navegacion.png){#fig:navegacion nota="Desde el menú se llega a cualquier página en un clic; todas consultan la misma API. Elaboración propia con Graphviz (docs/amsi/diagramas/mapa_navegacion.dot)."}

La navegación es plana: ninguna página está a más de un clic, lo que conviene a usuarios con poca experiencia. Todas las
páginas leen y modifican la misma sesión por medio de la API, de modo que una operación hecha en una página se refleja en
las demás.

**Prototipos.** Las capturas de las páginas se tomaron sobre la web en ejecución con la semilla 20261129 y el buffer
estático. Son anteriores a dos correcciones visuales que se describen junto a cada figura, y falta la del tablero, que
queda como recuadro pendiente (@fig:captura-dashboard).

![Página Dashboard (#/dashboard).](img/generadas/captura-pendiente.png){#fig:captura-dashboard width=8cm nota="Captura pendiente: el autor debe sustituir el recuadro por una captura del tablero."}

El tablero reúne los indicadores de la sesión (pedidos por estado, buffer, cola, pendientes de carga, entregas y pilas de
la auditoría) y la ocupación de cada vehículo; su captura queda pendiente. Los pedidos se registran y consultan en su
propia página (@fig:captura-pedidos).

![Página Pedidos (#/pedidos).](img/capturas/dashboard.png){#fig:captura-pedidos nota="Captura de la web en ejecución, anterior a ocultar la sección «Próximamente» de la barra lateral. Elaboración propia."}

La captura muestra la página de pedidos de una sesión recién iniciada con 30 pedidos. Arriba está el buscador de guías,
que compara la tabla hash, O(1), contra la búsqueda secuencial, O(n), con el ejemplo GUIA-000001. Debajo, la tabla de
pedidos de la sesión ofrece filtros por estado, por prioridad y por texto (folio, cliente o guía), el botón «+ Nuevo
pedido» y, en cada fila, el folio, la prioridad (Estandar o Express), el estado (todos «En cola»), el peso, el número de
paquetes, el cliente, el domicilio de destino y las acciones «Ver» y «Cancelar». En la barra lateral todavía aparece la
sección «Próximamente» (Catálogo, Ordenamiento visual y Benchmark), que en la versión actual está oculta. El despacho
muestra las estructuras en acción (@fig:captura-despacho).

![Página Recepción y despacho (#/despacho).](img/capturas/pedidos.png){#fig:captura-despacho nota="Captura de la web en ejecución. Elaboración propia."}

La captura corresponde al momento en que se generaron 10 pedidos nuevos al buffer. A la izquierda, el buffer estático
se dibuja como un anillo de 50 casillas con 10 ocupadas (folios 51 a 60), con los índices «frente [0]» y «final [10]»;
el color de cada casilla distingue los pedidos Express de los estándar. A la derecha, la tabla de la sesión resume 60
pedidos y 4 despachados pendientes de carga: los folios 51 a 60 están «Registrado» porque siguen en el buffer, y los
anteriores ya están «En cola». Los botones de la parte superior ejecutan cada paso del proceso: generar, procesar la
recepción, despachar el siguiente y cancelar un folio. La red de calles tiene su página (@fig:captura-red).

![Página Red y rutas (#/red).](img/capturas/despacho.png){#fig:captura-red nota="Captura de la web en ejecución. Elaboración propia."}

La captura detiene la animación de Dijkstra desde ALM-01 en el paso 11 de 17, cuando se extrae DOM-07 con 24 km como
distancia definitiva y la relajación hacia ALM-02 no mejora (25 contra 38). En el mapa, cada nodo muestra su distancia
provisional, las aristas azules forman el árbol de predecesores y los nodos aún no alcanzados marcan ∞. A la derecha, la
tabla de estado lista distancia, predecesor y visitado por vértice, y la cola de prioridad muestra la eliminación
perezosa: la entrada vieja de ACO-04 con 26.5 km aparece tachada detrás de la nueva con 24.5 km. La última página
principal es la de la flota (@fig:captura-flota).

![Página Flota y reparto (#/flota).](img/capturas/red.png){#fig:captura-flota nota="Captura de la web en ejecución, anterior a la corrección del texto del recorrido, que mostraba «nullnull» al final. Elaboración propia."}

La captura muestra los tres vehículos con su ocupación: VAN-150 está en ruta con 112.3 de 150 kg (75 %) y dos pedidos
Express con los botones «Entregar» y «Entrega fallida»; CAM-200 (96 %, 192.1 de 200 kg) y CAM-300 (97 %, 292.3 de
300 kg) están en base con sus pedidos asignados. Debajo, el recorrido actual de VAN-150 por vecino más cercano sobre
rutas mínimas, ALM-01 → DOM-01 → DOM-05 → DOM-10 → ALM-01, de 67.3 km, se dibuja en morado sobre el mapa con las
paradas numeradas, y la tabla de tramos empieza con ALM-01 → ACO-01 (8.5 km). El aviso de la esquina confirma la entrega
del pedido 6 del mismo vehículo. En esta captura, el texto del recorrido termina en «kmnullnull», un defecto de
presentación que ya se corrigió: los avisos opcionales ya no se imprimen cuando no aplican.

Las páginas siguen las mismas pautas: cada formulario valida en el servidor y muestra el campo inválido; cada error se
presenta en un aviso rojo con su tipo y la estructura que lo lanzó; y las animaciones (montículo, Dijkstra y pilas de la
auditoría) reproducen la traza que calcula C#, sin lógica de negocio en JavaScript.
