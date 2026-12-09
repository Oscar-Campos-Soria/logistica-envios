<!-- Generado por scripts/amsi/verificar_modelos.py. No editar a mano. -->

| Elemento modelado | Modelo | Implementación (archivo) | Prueba |
|--------------------|-------------|--------------------------|------------------|
| UC1 Registrar pedido | Caso de uso | `src/Logistica.Servicios/Despacho/ServicioRegistroPedidos.cs` (`ServicioRegistroPedidos.RegistrarManual`) | `ServiciosDeAplicacionTests` |
| UC1a Indexar guías en el catálogo | Caso de uso | `src/Logistica.Servicios/Catalogo/ServicioCatalogo.cs` (`ServicioCatalogo.Registrar`) | `CatalogoTests` |
| UC7 Buscar guía | Caso de uso | `src/Logistica.Servicios/Catalogo/ServicioCatalogo.cs` (`ServicioCatalogo.CompararBusquedas`) | `CatalogoTests` |
| UC8 Consultar pedidos | Caso de uso | `src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs` (`ServicioAuditoria.RegistrosDePedido`) | `ServicioAuditoriaTests` |
| UC2 Procesar recepción | Caso de uso | `src/Logistica.Servicios/Despacho/ServicioDespacho.cs` (`ServicioDespacho.ProcesarRecepcion`) | `ServicioDespachoTests` |
| UC2b Despachar pedido | Caso de uso | `src/Logistica.Servicios/Auditoria/OperacionDespachar.cs` (`OperacionDespachar.Ejecutar`) | `ServicioAuditoriaTests` |
| UC2c Cancelar pedido | Caso de uso | `src/Logistica.Servicios/Auditoria/OperacionCancelarPedido.cs` (`OperacionCancelarPedido.Ejecutar`) | `PendientesDeCargaTests` |
| UC9 Ordenar lote de paquetes | Caso de uso | `src/Logistica.Servicios/Lotes/ServicioOrdenamientoLotes.cs` (`ServicioOrdenamientoLotes.Ordenar`) | `LotesTests` |
| UCA Registrar en la auditoría | Caso de uso | `src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs` (`ServicioAuditoria.Ejecutar`) | `ServicioAuditoriaTests` |
| UC3 Asignar carga a la flota | Caso de uso | `src/Logistica.Servicios/AsignacionCarga/ServicioAsignacionCarga.cs` (`ServicioAsignacionCarga.AsignarPendientes`) | `AsignacionCargaTests` |
| UC4 Calcular ruta mínima | Caso de uso | `src/Logistica.Servicios/Ruteo/ServicioRuteo.cs` (`ServicioRuteo.CalcularRuta`) | `ServicioRuteoTests` |
| UC4b Planificar recorrido | Caso de uso | `src/Logistica.Servicios/Ruteo/ServicioRuteo.cs` (`ServicioRuteo.PlanificarRecorrido`) | `ServicioRuteoTests` |
| UC5 Salir a ruta | Caso de uso | `src/Logistica.Servicios/Reparto/ServicioReparto.cs` (`ServicioReparto.IniciarRuta`) | `ServicioRepartoTests` |
| UC5b Confirmar entrega | Caso de uso | `src/Logistica.Servicios/Reparto/ServicioReparto.cs` (`ServicioReparto.ConfirmarEntrega`) | `ServicioRepartoTests` |
| UC5c Registrar entrega fallida | Caso de uso | `src/Logistica.Servicios/Reparto/ServicioReparto.cs` (`ServicioReparto.RegistrarEntregaFallida`) | `ServicioRepartoTests` |
| UC5d Finalizar ruta | Caso de uso | `src/Logistica.Servicios/Reparto/ServicioReparto.cs` (`ServicioReparto.FinalizarRuta`) | `ServicioRepartoTests` |
| UCA2 Registrar en la auditoría | Caso de uso | `src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs` (`ServicioAuditoria.Ejecutar`) | `ServicioAuditoriaTests` |
| UC10 Administrar clientes | Caso de uso | `src/Logistica.Servicios/Clientes/ServicioClientes.cs` (`ServicioClientes.Agregar`) | `ServiciosDeAplicacionTests` |
| UC11 Administrar la flota | Caso de uso | `src/Logistica.Servicios/Flota/ServicioFlota.cs` (`ServicioFlota.Agregar`) | `AsignacionCargaTests` |
| UC6 Deshacer operación | Caso de uso | `src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs` (`ServicioAuditoria.Deshacer`) | `ServicioAuditoriaTests` |
| UC6b Rehacer operación | Caso de uso | `src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs` (`ServicioAuditoria.Rehacer`) | `ServicioAuditoriaTests` |
| UC12 Consultar bitácora e indicadores | Caso de uso | `src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs` (`ServicioAuditoria.Bitacora`) | `ServicioAuditoriaTests` |
| UC13 Ejecutar la demostración | Caso de uso | `src/Logistica.Consola/Demo/GuionDemostracion.cs` (`GuionDemostracion.Ejecutar`) | `AplicacionTests` |
| 1.0 Recepción | Proceso del DFD | `src/Logistica.Servicios/Despacho/ServicioRegistroPedidos.cs` | `ServiciosDeAplicacionTests` |
| 2.0 Despacho priorizado | Proceso del DFD | `src/Logistica.Servicios/Despacho/ServicioDespacho.cs` | `ServicioDespachoTests` |
| 3.0 Indexación de guías | Proceso del DFD | `src/Logistica.Servicios/Catalogo/ServicioCatalogo.cs` | `CatalogoTests` |
| 4.0 Asignación de carga | Proceso del DFD | `src/Logistica.Servicios/AsignacionCarga/ServicioAsignacionCarga.cs` | `AsignacionCargaTests` |
| 5.0 Cálculo de rutas | Proceso del DFD | `src/Logistica.Servicios/Ruteo/ServicioRuteo.cs` | `ServicioRuteoTests` |
| 6.0 Reparto | Proceso del DFD | `src/Logistica.Servicios/Reparto/ServicioReparto.cs` | `ServicioRepartoTests` |
| 7.0 Auditoría | Proceso del DFD | `src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs` | `ServicioAuditoriaTests` |
| D1 Buffer de recepción | Almacén del DFD | `src/Logistica.Servicios/Despacho/IBufferRecepcion.cs` | `ServicioDespachoTests` |
| D2 Cola de despacho | Almacén del DFD | `src/Logistica.Estructuras/NoLineales/ColaPrioridad.cs` | `ColaPrioridadTests` |
| D3 Catálogo de guías | Almacén del DFD | `src/Logistica.Servicios/Catalogo/ServicioCatalogo.cs` | `CatalogoTests` |
| D4 Red logística | Almacén del DFD | `src/Logistica.Servicios/Ruteo/RedLogistica.cs` | `RedLogisticaTests` |
| D5 Flota | Almacén del DFD | `src/Logistica.Servicios/Flota/ServicioFlota.cs` | `AsignacionCargaTests` |
| D6 Bitácora e historial | Almacén del DFD | `src/Logistica.Servicios/Auditoria/ServicioAuditoria.cs` | `ServicioAuditoriaTests` |
| Cliente | Clase del dominio | `src/Logistica.Dominio/Entidades/Cliente.cs` | `ClienteTests` |
| Pedido | Clase del dominio | `src/Logistica.Dominio/Entidades/Pedido.cs` | `PedidoTests` |
| Paquete | Clase del dominio | `src/Logistica.Dominio/Entidades/Paquete.cs` | `PaqueteTests` |
| Vehículo | Clase del dominio | `src/Logistica.Dominio/Entidades/Vehiculo.cs` | `VehiculoTests` |
| NodoDistribucion | Clase del dominio | `src/Logistica.Dominio/Entidades/NodoDistribucion.cs` | `RedVialTests` |
| ConexionVial | Clase del dominio | `src/Logistica.Dominio/Entidades/ConexionVial.cs` | `RedLogisticaTests` |
| TransicionesPedido | Clase del dominio | `src/Logistica.Dominio/Entidades/TransicionesPedido.cs` | `TransicionesPedidoTests` |
| ClavePrioridadDespacho | Clase del dominio | `src/Logistica.Dominio/Entidades/ClavePrioridadDespacho.cs` | `ClavePrioridadDespachoTests` |
| Prioridad | Enumeración del dominio | `src/Logistica.Dominio/Enumeraciones/Prioridad.cs` | `ClavePrioridadDespachoTests` |
| EstadoPedido | Enumeración del dominio | `src/Logistica.Dominio/Enumeraciones/EstadoPedido.cs` | `TransicionesPedidoTests` |
| EstadoVehiculo | Enumeración del dominio | `src/Logistica.Dominio/Enumeraciones/EstadoVehiculo.cs` | `ServicioRepartoTests` |
| TipoNodo | Enumeración del dominio | `src/Logistica.Dominio/Enumeraciones/TipoNodo.cs` | `RedLogisticaTests` |
| Estado AsignadoAVehiculo | Estados del pedido | `src/Logistica.Dominio/Entidades/TransicionesPedido.cs` | `TransicionesPedidoTests` |
| Estado Cancelado | Estados del pedido | `src/Logistica.Dominio/Entidades/TransicionesPedido.cs` | `TransicionesPedidoTests` |
| Estado Despachado | Estados del pedido | `src/Logistica.Dominio/Entidades/TransicionesPedido.cs` | `TransicionesPedidoTests` |
| Estado EnColaDespacho | Estados del pedido | `src/Logistica.Dominio/Entidades/TransicionesPedido.cs` | `TransicionesPedidoTests` |
| Estado EnRuta | Estados del pedido | `src/Logistica.Dominio/Entidades/TransicionesPedido.cs` | `TransicionesPedidoTests` |
| Estado Entregado | Estados del pedido | `src/Logistica.Dominio/Entidades/TransicionesPedido.cs` | `TransicionesPedidoTests` |
| Estado Registrado | Estados del pedido | `src/Logistica.Dominio/Entidades/TransicionesPedido.cs` | `TransicionesPedidoTests` |

: Matriz de consistencia entre los elementos modelados, su implementación y su prueba (scripts/amsi/verificar_modelos.py). {#tbl:consistencia}
