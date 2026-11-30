# Pruebas de mutación ("meter un error") registradas

Cada mutación se introdujo a mano en el código, se ejecutaron las pruebas indicadas, se copió su salida real y se
revirtió el cambio (las pruebas completas volvieron a pasar). Este archivo es la fuente de las cifras de la sección
10.7 del reporte.

| # | Checkpoint | Mutación | Pruebas que la detectaron | Salida real (extracto) |
|---|---|---|---|---|
| 1 | 9 | `src/Logistica.Servicios/Despacho/ServicioDespacho.cs`: se comentó `_activos.Eliminar(obsoleto.Folio);` (un pedido cancelado queda en la tabla de activos) | `EstabilidadMemoriaTests.CiclosDeVida_...` y `PedidosCancelados_TrasDescargarse_NoQuedanRetenidos` | `residual = 359,200 B (199.6 B/ciclo); un pedido retenido cuesta 128 B -> umbral = 115,200 B`; `El pedido cancelado del ciclo 1 sigue retenido.` |
| 2 | 9 | Archivo temporal `src/Logistica.Servicios/MutacionCi.cs` con `var x = new List<int>();` | paso de `grep` del CI | `::error::Uso prohibido fuera de Benchmark y RelojSistema:` / `src/Logistica.Servicios/MutacionCi.cs:1:var x = new List<int>();` (código de salida 1) |
| 3 | 9 | README con la ruta inexistente `scripts/no_existe.py` | `scripts/verificar_readme.py` | `FALTA [codigo] scripts/no_existe.py` / `94 rutas revisadas, 1 faltantes.` (código de salida 1) |
| 4 | 9b | `src/Logistica.Estructuras/Lineales/ArregloDinamico.cs`: en `EliminarEn` se comentó `_elementos[_contar] = default!;` (la casilla liberada conserva la referencia) | `LiberacionMemoriaTests.ArregloDinamico_EliminarEn_NoRetieneReferencias` y `EstabilidadMemoriaTests.PedidosEntregadosPorElReparto_...` | `El objeto 0 sigue vivo: la estructura retiene su referencia.`; `El pedido entregado 6 sigue retenido.` |
| 5 | 9b | `src/Logistica.Servicios/Reparto/OperacionConfirmarEntrega.cs`: se omitió `vehiculo.Descargar(_folio);` | regla de negocio de `FinalizarRuta` (la prueba falla antes de llegar al `WeakReference`) | `ReglaDeNegocioException : El vehiculo VAN-150 todavia lleva 6 pedido(s): confirme su entrega o registrela como fallida.` |
| 6 | 9c | `src/Logistica.Estructuras/NoLineales/Arboles/BalanceoAvl.cs`: en el caso DD se agregó `_ = nodo.Clave?.ToString();` (una asignación por rotación) | `TrazaAvlTests.Agregar_SinTraza_LasRotacionesNoAsignanMemoria` | `Expected: 73656` / `Actual: 96504` |

Pruebas rojas previas a una corrección (desarrollo guiado por pruebas, checkpoint 9b):

| Prueba | Fallo antes de la corrección |
|---|---|
| `AsignacionCargaTests.BestFit_VehiculoEnRuta_SeIgnoraAunqueSeaElMasAjustado` | `ReglaDeNegocioException : El vehiculo EN-RUTA esta en ruta: no acepta carga hasta regresar a su base.` |
| `AsignacionCargaTests.OperacionAsignar_VehiculoEnRuta_LanzaSinTocarElDespacho` | `Assert.Null() Failure: Value of type 'Nullable<DateTime>' has a value` |
