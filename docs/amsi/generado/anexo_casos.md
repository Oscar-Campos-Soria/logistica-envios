<!-- Generado por scripts/amsi/tablas.py. No editar a mano. -->

| Caso | Actores | Requisitos | Métodos que lo realizan | Endpoints |
|------------|----------|--------|--------------------|--------------|
| UC1a Indexar guías en el catálogo | (incluido por otro caso) | RF-07 | `ServicioCatalogo.Registrar` | — |
| UC7 Buscar guía | Recepcionista de almacén | RF-07, RF-08, RF-29 | `ServicioCatalogo.CompararBusquedas`; `ServicioCatalogo.ObtenerPorGuia` | `GET /api/guias/{guia}` |
| UC8 Consultar pedidos | Recepcionista de almacén, Despachador | RF-28 | `ServicioAuditoria.RegistrosDePedido` | `GET /api/pedidos`; `GET /api/pedidos/{folio:long}` |
| UC2 Procesar recepción | Despachador | RF-03, RF-04 | `ServicioDespacho.ProcesarRecepcion` | `POST /api/despacho/procesar` |
| UC9 Ordenar lote de paquetes | Despachador | RF-14 | `ServicioOrdenamientoLotes.Ordenar` | — |
| UCA Registrar en la auditoría | (incluido por otro caso) | RF-13 | `ServicioAuditoria.Ejecutar` | — |
| UC4b Planificar recorrido | Supervisor / auditor | RF-11 | `ServicioRuteo.PlanificarRecorrido` | `GET /api/flota/{placa}/recorrido` |
| UC5 Salir a ruta | Transportista | RF-12, RF-24 | `ServicioReparto.IniciarRuta`; `OperacionIniciarRuta.Ejecutar` | `POST /api/flota/{placa}/iniciar-ruta` |
| UC5c Registrar entrega fallida | Transportista | RF-12 | `ServicioReparto.RegistrarEntregaFallida`; `OperacionEntregaFallida.Ejecutar` | `POST /api/reparto/fallida/{folio:long}` |
| UC5d Finalizar ruta | Transportista | RF-12 | `ServicioReparto.FinalizarRuta`; `OperacionFinalizarRuta.Ejecutar` | `POST /api/flota/{placa}/finalizar-ruta` |
| UCA2 Registrar en la auditoría | (incluido por otro caso) | RF-13 | `ServicioAuditoria.Ejecutar` | — |
| UC10 Administrar clientes | Supervisor / auditor | RF-30 | `ServicioClientes.Agregar`; `ServicioClientes.Actualizar`; `ServicioClientes.Eliminar` | `GET /api/clientes`; `POST /api/clientes`; `PUT /api/clientes/{id:int}`; `DELETE /api/clientes/{id:int}` |
| UC11 Administrar la flota | Supervisor / auditor | RF-31 | `ServicioFlota.Agregar`; `ServicioFlota.Eliminar` | `POST /api/flota/vehiculos`; `DELETE /api/flota/vehiculos/{placa}` |
| UC6 Deshacer operación | Supervisor / auditor | RF-13, RF-22 | `ServicioAuditoria.Deshacer` | `POST /api/auditoria/deshacer` |
| UC6b Rehacer operación | Supervisor / auditor | RF-13 | `ServicioAuditoria.Rehacer` | `POST /api/auditoria/rehacer` |
| UC12 Consultar bitácora e indicadores | Supervisor / auditor | RF-20, RF-22 | `ServicioAuditoria.Bitacora` | `GET /api/auditoria`; `GET /api/dashboard` |
| UC13 Ejecutar la demostración | Expositor / evaluador | RF-16, RF-21, RF-23, RF-02, RF-17, RF-26 | `GuionDemostracion.Ejecutar`; `GeneradorDatos.GenerarPedidos` | `POST /api/sesion/reiniciar`; `POST /api/despacho/generar` |

: Especificación resumida de los casos de uso restantes (fuente: docs/reporte/datos/casos_uso.json). {#tbl:anexo-casos}
