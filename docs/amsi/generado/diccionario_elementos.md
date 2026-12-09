<!-- Generado por scripts/amsi/tablas.py. No editar a mano. -->

| Elemento | Tipo | Longitud | Dominio (validación real) | Ejemplo | Dónde se valida |
|-------------|-----------|---------|----------------------|-----------|--------------|
| numero_guia | cadena | 11 a 15 | «GUIA-» seguido de 6 a 10 dígitos (0 a 9) | `GUIA-000123` | `Validar.NumeroGuia` |
| peso_kg | decimal | — | mayor que 0 y hasta 1000 kg; en el alta manual, de 0.1 a 1000 kg | `12.5` | `Validar.Positivo, ServicioRegistroPedidos.Validado` |
| codigo_postal | cadena | 5 | exactamente 5 dígitos (0 a 9) | `25733` | `Validar.CodigoPostal` |
| prioridad | enumeración | — | Express | Estándar | `Express` | `Prioridad` |
| folio | entero largo | — | consecutivo desde 1, asignado por el generador | `42` | `GeneradorDatos` |
| id_cliente | entero | — | consecutivo desde 1 | `7` | `ServicioClientes.Agregar` |
| nombre_cliente | cadena | 1 a 100 | obligatorio, sin espacios al inicio ni al final | `Ferretería Monclova` | `Validar.Texto` |
| codigo_nodo | cadena | 6 | tipo y número: ALM-nn, ACO-nn o DOM-nn | `DOM-07` | `RedEjemplo (red de ejemplo)` |
| tipo_nodo | enumeración | — | AlmacenCentral | CentroAcopio | Domicilio | `Domicilio` | `TipoNodo` |
| placa | cadena | 5 a 9 | expresión regular ^[A-Z]{2,4}-[0-9]{2,4}$ (2 a 4 letras, guion, 2 a 4 dígitos) | `VAN-150` | `ServicioFlota.Agregar` |
| capacidad_kg | decimal | — | mayor que 0 | `300` | `Validar.Positivo` |
| estado_pedido | enumeración | — | Registrado | EnColaDespacho | Despachado | AsignadoAVehiculo | EnRuta | Entregado | Cancelado | `EnColaDespacho` | `EstadoPedido` |
| estado_vehiculo | enumeración | — | EnBase | EnRuta | `EnBase` | `EstadoVehiculo` |
| distancia_km | decimal | — | mayor que 0 | `3.4` | `ConexionVial` |
| fecha_registro | fecha y hora | — | obligatoria; la asigna el reloj del sistema | `2026-11-29 10:15` | `Pedido` |

: Diccionario de datos: elementos con tipo, longitud, dominio y ejemplo, tomados de las validaciones del código. {#tbl:dd-elementos}
