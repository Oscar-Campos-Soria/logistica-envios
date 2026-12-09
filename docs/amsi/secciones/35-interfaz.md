## Diseño de la interfaz

La web es una aplicación de una sola página con un menú lateral siempre visible y siete páginas, que se eligen con la
ruta después del símbolo `#`. La @fig:navegacion es su mapa de navegación, generado desde las rutas de
`src/Logistica.Web/wwwroot/js/app.js`.

![Mapa de navegación de la versión web.](img/generadas/mapa_navegacion.png){#fig:navegacion nota="Desde el menú se llega a cualquier página en un clic; todas consultan la misma API. Elaboración propia con Graphviz (docs/amsi/diagramas/mapa_navegacion.dot)."}

La navegación es plana: ninguna página está a más de un clic, lo que conviene a usuarios con poca experiencia. Todas las
páginas leen y modifican la misma sesión por medio de la API, de modo que una operación hecha en una página se refleja en
las demás.

**Prototipos.** Las capturas de las páginas se tomarían con `firefox --headless --screenshot` sobre la web en ejecución;
en el equipo de desarrollo no hay un navegador instalado para hacerlo de forma automática, por lo que se dejan como
pendientes los recuadros de las cinco páginas principales. La primera es el tablero (@fig:captura-dashboard).

![Página Dashboard (#/dashboard).](img/generadas/captura-pendiente.png){#fig:captura-dashboard width=8cm nota="Captura pendiente: el autor debe sustituir el recuadro por img/capturas/dashboard.png."}

El tablero reúne los indicadores de la sesión (pedidos por estado, buffer, cola, pendientes de carga, entregas y pilas de
la auditoría) y la ocupación de cada vehículo. Los pedidos se registran y consultan en su propia página
(@fig:captura-pedidos).

![Página Pedidos (#/pedidos).](img/generadas/captura-pendiente.png){#fig:captura-pedidos width=8cm nota="Captura pendiente: el autor debe sustituir el recuadro por img/capturas/pedidos.png."}

La página de pedidos da de alta un pedido con sus paquetes, filtra la lista por estado y busca una guía en el catálogo.
El despacho muestra las estructuras en acción (@fig:captura-despacho).

![Página Despacho (#/despacho).](img/generadas/captura-pendiente.png){#fig:captura-despacho width=8cm nota="Captura pendiente: el autor debe sustituir el recuadro por img/capturas/despacho.png."}

En el despacho, el buffer de recepción y el montículo se animan paso a paso al procesar la recepción y al despachar el
pedido más urgente. La red de calles tiene su página (@fig:captura-red).

![Página Red y rutas (#/red).](img/generadas/captura-pendiente.png){#fig:captura-red width=8cm nota="Captura pendiente: el autor debe sustituir el recuadro por img/capturas/red.png."}

La página de la red dibuja el mapa y anima Dijkstra al calcular la ruta mínima entre dos nodos. La última página
principal es la de la flota (@fig:captura-flota).

![Página Flota y reparto (#/flota).](img/generadas/captura-pendiente.png){#fig:captura-flota width=8cm nota="Captura pendiente: el autor debe sustituir el recuadro por img/capturas/flota.png."}

La página de la flota administra los vehículos, asigna la carga y lleva el reparto, con el recorrido de cada vehículo
sobre el mapa.

Las páginas siguen las mismas pautas: cada formulario valida en el servidor y muestra el campo inválido; cada error se
presenta en un aviso rojo con su tipo y la estructura que lo lanzó; y las animaciones (montículo, Dijkstra y pilas de la
auditoría) reproducen la traza que calcula C#, sin lógica de negocio en JavaScript.
