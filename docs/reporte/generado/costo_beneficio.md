<!-- Generado por scripts/reporte/costo_beneficio.py desde docs/reporte/supuestos/costo_beneficio.json. No editar a mano. -->

| Parámetro | Valor | Justificación |
|--------------------------|----------:|------------------------------------------------|
| vehiculos | 3 | Igual que la flota de la demostración (VAN-150, CAM-200 y CAM-300). |
| envios por dia | 300 | Volumen supuesto de una empresa local pequeña. |
| dias habiles por mes | 26 | Lunes a sábado. |
| personas | 4 | Recepcionista, despachador, un transportista y el supervisor. |
| horas por persona | 3 | Una sesión práctica con la demostración guiada y la versión web. |
| costo hora operativo | 70 | Supuesto: salario por hora del personal operativo. |
| km por dia por vehiculo | 120 | SUPUESTO: recorrido diario de una unidad de reparto urbano. |
| reduccion km por rutas minimas | 0.08 | SUPUESTO: fracción de km que se ahorran al seguir rutas mínimas y recorridos planificados en lugar de rutas empíricas. |
| rendimiento km por litro | 8 | SUPUESTO: rendimiento de una camioneta de reparto. |
| precio litro | 24.5 | SUPUESTO: precio de referencia de la gasolina; no es un dato oficial. |
| minutos ahorrados despacho por dia | 20 | SUPUESTO: tiempo que el despachador deja de dedicar a decidir a mano el orden de salida. |
| costo hora despachador | 70 | SUPUESTO. |
| tasa entregas fallidas | 0.05 | SUPUESTO: fracción de envíos con entrega fallida antes del sistema. |
| reduccion relativa fallidas | 0.1 | SUPUESTO: fracción de esas fallas que se evita con la ruta planificada y el seguimiento por estados. |
| costo por reentrega | 45 | SUPUESTO: costo operativo de volver a salir con un pedido. |
| horizonte meses | 12 | Un año de operación. |
| tasa descuento anual | 0.12 | SUPUESTO: costo de oportunidad del dinero; se convierte a tasa mensual equivalente. |
| tarifa practicante por hora | 55 | Supuesto: apoyo económico de un practicante de licenciatura (unos 8,800 MXN al mes por 160 h). |
| equipo de computo | 0 | Se usa el equipo existente (el de entorno.txt); no hay compra. |
| licencias | 0 | Todas las dependencias son de código abierto (sección 03, viabilidad legal). |
| hospedaje mensual | 0 | La versión web corre en la red local (localhost); no hay servidor público. |
| mantenimiento mensual (horas) | 4 | Correcciones y ajustes menores, a la tarifa del practicante. |

: Supuestos del escenario hipotético (docs/reporte/supuestos/costo_beneficio.json). {#tbl:cb-supuestos}

| Concepto | Monto (MXN) |
|---|---:|
| Desarrollo (112 h) | 6,160 |
| Capacitación | 840 |
| **Inversión inicial (mes 0)** | **7,000** |
| Mantenimiento mensual | 220 |
| Ahorro mensual por ruteo (749 km) | 2,293 |
| Ahorro mensual en despacho | 607 |
| Ahorro mensual en reentregas (39 evitadas) | 1,755 |
| **Beneficio mensual total** | **4,655** |

: Costos y beneficios mensuales del escenario base. {#tbl:cb-base}

| Mes | Flujo neto | Acumulado | Acumulado descontado |
|---:|---:|---:|---:|
| 0 | −7,000 | −7,000 | −7,000 |
| 1 | 4,435 | −2,565 | −2,607 |
| 2 | 4,435 | 1,870 | 1,745 |
| 3 | 4,435 | 6,305 | 6,056 |
| 4 | 4,435 | 10,739 | 10,327 |
| 5 | 4,435 | 15,174 | 14,557 |
| 6 | 4,435 | 19,609 | 18,747 |
| 7 | 4,435 | 24,044 | 22,899 |
| 8 | 4,435 | 28,479 | 27,011 |
| 9 | 4,435 | 32,914 | 31,084 |
| 10 | 4,435 | 37,349 | 35,119 |
| 11 | 4,435 | 41,784 | 39,117 |
| 12 | 4,435 | 46,218 | 43,076 |

: Flujo mensual del escenario base (MXN). {#tbl:cb-flujo}

| Escenario | Reducción de km | Costo de desarrollo | VPN (MXN) | TIR mensual | B/C | ROI | Recuperación | Recuperación descontada |
|-----------|---------:|---------------:|------------:|------:|-----:|------:|------------:|------------:|
| Pesimista | 3 % | ×2 (12,320) | 20,733 | 20.3 % | 2.33 | 145 % | 4.4 meses | 4.5 meses |
| Base | 8 % | ×1 (6,160) | 43,076 | 63.2 % | 5.54 | 479 % | 1.6 meses | 1.6 meses |
| Optimista | 12 % | ×0.8 (4,928) | 57,255 | 96.7 % | 7.94 | 728 % | 1.0 meses | 1.0 meses |

: Indicadores a 12 meses por escenario. {#tbl:cb-sensibilidad}

Punto de equilibrio: con la reducción de km del escenario base, el VPN llega a cero cuando el costo de desarrollo se multiplica por 7.99 (unos 49,236 MXN).
