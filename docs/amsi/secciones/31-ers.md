## Especificación de requisitos

La especificación sigue la estructura de IEEE 830 (IEEE, 1998), con los atributos de calidad de ISO/IEC/IEEE 29148
(ISO/IEC/IEEE, 2018). Los requisitos se tomaron de lo que el sistema realmente hace (menús de la consola, servicios y
endpoints de la web) y están en `docs/reporte/datos/requerimientos.json`; `scripts/reporte/verificar_trazabilidad.py`
comprueba que cada archivo, prueba y endpoint citado existe.

### Introducción

- **Propósito.** Definir los requisitos del sistema de gestión logística de la paquetería del caso, para validarlos con
  los usuarios y verificar su implementación.
- **Alcance.** El sistema registra pedidos, los despacha por urgencia, indexa las guías, asigna la carga a la flota,
  calcula rutas, controla el reparto y audita cada operación con deshacer y rehacer; se usa por consola o por una web
  local. Quedan fuera la facturación, la persistencia en base de datos y la autenticación (sección 2.3).
- **Definiciones.** Los términos están en el glosario (@tbl:glosario). RF: requisito funcional; RNF: requisito no
  funcional; MoSCoW: Must (indispensable), Should (importante), Could (deseable), Won't (fuera de esta versión).
- **Referencias.** IEEE 830, ISO/IEC/IEEE 29148, ISO/IEC 25010 y la guía del proyecto integrador.
- **Visión general.** La descripción general presenta el contexto; los requisitos específicos, las interfaces, los RF y
  los RNF, y al final las historias de usuario de los diez RF principales.

### Descripción general

- **Perspectiva del producto.** Sistema autónomo de siete proyectos por capas: estructuras de datos propias, dominio,
  servicios, consola, web, banco de pruebas y pruebas (sección 3.5).
- **Funciones del producto.** Recepción, despacho priorizado, catálogo de guías, asignación de carga, rutas, reparto,
  auditoría y altas, bajas y cambios de clientes y vehículos.
- **Características de los usuarios.** Recepcionista, despachador, transportista y supervisor, con conocimientos básicos
  de computación; el expositor usa la demostración guiada.
- **Restricciones.** Las estructuras de datos se implementan desde cero: un analizador hace fallar la compilación si en
  `src` aparece una colección de la biblioteca estándar o LINQ (regla del proyecto); la web solo escucha en `localhost`.
- **Suposiciones y dependencias.** Equipo con .NET 10; datos ficticios con semilla; red vial de ejemplo.

### Requisitos específicos: interfaces

- **De usuario.** Consola con menús por módulo (recepción y despacho, catálogo, flota y carga, red y rutas, ordenamiento,
  auditoría, casos de borde) y web con siete páginas (sección 3.6); cada error se muestra con su tipo y la estructura que
  lo lanzó.
- **De hardware.** Una computadora personal; no hay dispositivos especiales.
- **De software.** Runtime de .NET 10 y, para la web, el marco compartido de ASP.NET Core y un navegador moderno.
- **De comunicaciones.** HTTP con JSON sobre la interfaz de bucle local (`http://localhost:5080`), con 32 endpoints bajo
  `/api/`<!-- fuente: salida de scripts/reporte/verificar_trazabilidad.py -->; los errores siguen el formato ProblemDetails.

### Requisitos funcionales

Son 31 requisitos funcionales: 15 Must, 14 Should y 2 Could<!-- fuente: docs/reporte/datos/requerimientos.json -->. Para
cada uno, la @tbl:ers-rf da su identificación, prioridad, fuente y criterio de verificación; la @tbl:ers-rf-proceso, sus
entradas, proceso y salidas; y la @tbl:ers-rf-traza, su trazabilidad a casos de uso, clases y pruebas.

<!-- incluir: generado/ers_rf.md -->

<!-- incluir: generado/ers_rf_proceso.md -->

<!-- incluir: generado/ers_rf_traza.md -->

### Requisitos no funcionales

Los 12 requisitos no funcionales de la @tbl:ers-rnf tienen una meta medible, el valor medido y su verificación.

<!-- incluir: generado/ers_rnf.md -->

### Historias de usuario

Las historias de usuario expresan los diez RF principales desde el punto de vista de cada rol, con criterios de
aceptación en la forma Dado/Cuando/Entonces (Cohn, 2004) (@tbl:historias).

| RF | Historia de usuario | Criterio de aceptación |
|------|---------------------------------|---------------------------------|
| RF-01 | Como recepcionista quiero registrar un pedido con sus paquetes para que entre a la fila de atención con su guía. | **Dado** un cliente existente y paquetes de 0.1 a 1000 kg, **cuando** registro el pedido, **entonces** recibo su folio y sus guías y el pedido queda Registrado en el buffer. |
| RF-05 | Como despachador quiero despachar siempre el pedido más urgente para no retrasar los envíos Express. | **Dado** un Express y un Estándar en la cola, **cuando** despacho, **entonces** sale el Express; a igual prioridad, el más antiguo. |
| RF-06 | Como despachador quiero cancelar un pedido por su folio para atender la solicitud del cliente. | **Dado** un pedido sin cargar, **cuando** lo cancelo, **entonces** queda Cancelado, no vuelve a salir de la cola y la cancelación se puede deshacer. |
| RF-07 | Como recepcionista quiero buscar una guía para responder al cliente al instante. | **Dado** un número de guía registrado, **cuando** lo busco, **entonces** veo el paquete; **dado** uno inexistente, veo un aviso de clave no encontrada. |
| RF-08 | Como supervisor quiero listar las guías en orden y consultar un rango para revisar los envíos de un periodo. | **Dado** un rango de guías, **cuando** lo consulto, **entonces** obtengo solo las guías del rango, en orden ascendente. |
| RF-09 | Como supervisor quiero asignar la carga a la flota para aprovechar la capacidad de cada vehículo. | **Dado** un pedido que cabe en dos vehículos en base, **cuando** asigno, **entonces** va al de menor capacidad sobrante; **dado** uno que no cabe ahora, la asignación se detiene sin adelantar al siguiente. |
| RF-10 | Como transportista quiero conocer la ruta mínima entre dos puntos para recorrer menos kilómetros. | **Dado** un origen y un destino alcanzable, **cuando** calculo la ruta, **entonces** obtengo los tramos y la distancia mínima; si es inalcanzable, un aviso de camino inexistente. |
| RF-12 | Como transportista quiero salir a ruta y registrar cada entrega para que el cliente conozca el resultado. | **Dado** un vehículo en base con carga, **cuando** salgo a ruta y confirmo una entrega, **entonces** el pedido queda Entregado; si falla, vuelve a pendientes de carga con su motivo. |
| RF-13 | Como supervisor quiero deshacer y rehacer operaciones para corregir errores sin perder el rastro. | **Dado** un despacho ejecutado, **cuando** lo deshago, **entonces** el pedido vuelve a la cola y la bitácora registra el deshacer; **cuando** lo rehago, vuelve a despacharse. |
| RF-27 | Como recepcionista quiero que el formulario me indique el dato inválido para corregirlo sin perder lo capturado. | **Dado** un paquete de 0 kg, **cuando** envío el formulario, **entonces** recibo un error 400 que nombra el campo y no se registra nada. |

: Historias de usuario de los diez RF principales con sus criterios de aceptación. {#tbl:historias}

Como requisitos **Won't** quedan la persistencia en base de datos, la autenticación de usuarios, la publicación en un
servidor público y el uso de una red vial real (sección 4.4).
