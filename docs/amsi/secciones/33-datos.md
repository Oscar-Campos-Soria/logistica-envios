## Modelado de datos

### Modelo entidad-relación conceptual

El modelo conceptual en notación de Chen (1976) representa las entidades como rectángulos, sus atributos como elipses
(la clave subrayada), las relaciones como rombos y la cardinalidad junto a cada entidad (@fig:er-chen).

![Modelo entidad-relación conceptual en notación de Chen.](img/generadas/er_chen.png){#fig:er-chen nota="Las cardinalidades (en rojo) se leen junto a cada entidad. Elaboración propia con matplotlib (scripts/amsi/diagramas.py)."}

El modelo tiene cinco entidades y seis relaciones. La relación «conecta» es recursiva y de muchos a muchos sobre NODO:
representa las calles, con sus atributos distancia y doble sentido. La relación «transporta» es 1:N y opcional del lado
del pedido: un pedido solo tiene vehículo mientras está cargado o en ruta. La prioridad aparece en el pedido y en cada
paquete porque la del pedido se deriva de sus paquetes (es Express si alguno lo es); en el modelo lógico se conserva
solo en el paquete.

### Modelo lógico

El modelo lógico en notación de pata de gallo (crow's foot) traduce el conceptual a tablas con claves primarias (PK),
foráneas (FK) y tipos (@fig:er-logico). La relación recursiva N:M se resuelve con la tabla `conexion_vial`.

![Modelo lógico en notación de pata de gallo.](img/generadas/er_logico.png){#fig:er-logico nota="Barra doble: exactamente uno; círculo y pata: cero o muchos; barra y pata: uno o muchos; círculo y barra: cero o uno. Elaboración propia con Graphviz (docs/amsi/diagramas/er_logico.dot)."}

La única relación opcional en ambos extremos es la de `vehiculo` con `pedido`, cuya FK `placa` admite nulos. La
prioridad del pedido ya no se guarda: se calcula de sus paquetes, lo que evita la dependencia transitiva que se elimina en
la normalización.

### Normalización

La normalización parte de la hoja de control que la empresa del caso llevaría a mano (@tbl:sin-normalizar): una fila por
pedido, con los paquetes repetidos en la misma celda. Los datos son de ejemplo.

| Folio | Fecha | Cliente | Nombre del cliente | Domicilio | CP | Paquetes (guía, peso, prioridad) | Vehículo | Capacidad |
|------|------|--------|-----------|----------|------|-------------------|---------|----------|
| 41 | 29/11 10:15 | 7 | Ferretería Monclova | DOM-07 | 25733 | GUIA-000081, 12.5, Express; GUIA-000082, 3.0, Estándar | VAN-150 | 150 |
| 42 | 29/11 10:20 | 3 | Abarrotes Centro | DOM-01 | 25711 | GUIA-000083, 40.0, Estándar | VAN-150 | 150 |
| 43 | 29/11 10:31 | 7 | Ferretería Monclova | DOM-07 | 25733 | GUIA-000084, 1.2, Express | CAM-300 | 300 |

: Hoja de control de envíos sin normalizar (datos de ejemplo). {#tbl:sin-normalizar}

**Primera forma normal (1FN).** La columna «Paquetes» tiene un grupo repetido. Se separa cada paquete en su propia fila
y cada dato en su propia columna, con la clave compuesta (folio, guía); la fecha se omite en las tablas de ejemplo
por espacio y se comporta igual que el cliente (depende solo del folio) (@tbl:1fn).

| Folio | Guía | Cliente | Nombre | Domicilio | CP | Peso | Prioridad | Placa | Capacidad |
|------|------------|--------|-----------|----------|------|----|----------|--------|----------|
| 41 | GUIA-000081 | 7 | Ferretería Monclova | DOM-07 | 25733 | 12.5 | Express | VAN-150 | 150 |
| 41 | GUIA-000082 | 7 | Ferretería Monclova | DOM-07 | 25733 | 3.0 | Estándar | VAN-150 | 150 |
| 42 | GUIA-000083 | 3 | Abarrotes Centro | DOM-01 | 25711 | 40.0 | Estándar | VAN-150 | 150 |
| 43 | GUIA-000084 | 7 | Ferretería Monclova | DOM-07 | 25733 | 1.2 | Express | CAM-300 | 300 |

: Hoja de control en 1FN: valores atómicos y sin grupos repetidos. {#tbl:1fn}

**Segunda forma normal (2FN).** En la tabla en 1FN hay dependencias parciales de la clave (folio, guía): la fecha, el
cliente y el vehículo dependen solo del folio (folio → fecha, cliente, placa), y el peso y la prioridad, solo de la guía
(guía → peso, prioridad); de hecho la guía sola identifica al paquete y a su pedido (guía → folio). Se separan en una
tabla de pedidos y otra de paquetes (@tbl:2fn).

| Tabla | Columnas | Dependencias funcionales |
|--------|------------------|---------------------------|
| PEDIDO (2FN) | **folio**, fecha, cliente, nombre, domicilio, CP, placa, capacidad | folio → fecha, cliente, placa; cliente → nombre, domicilio; domicilio → CP; placa → capacidad |
| PAQUETE (2FN) | **guía**, folio, peso, prioridad | guía → folio, peso, prioridad |

: Tablas en 2FN: cada atributo depende de toda la clave. {#tbl:2fn}

**Tercera forma normal (3FN).** La tabla de pedidos en 2FN tiene dependencias transitivas: el nombre y el domicilio
dependen del cliente y no del folio (folio → cliente → nombre); el código postal depende del domicilio (domicilio → CP);
y la capacidad depende de la placa (folio → placa → capacidad). Se separan en tablas de clientes, nodos y vehículos
(@tbl:3fn). Con ello, el nombre de un cliente o la capacidad de un vehículo se guardan una sola vez y desaparecen las
anomalías de actualización: cambiar el nombre de un cliente ya no exige corregir cada pedido.

| Tabla | Clave primaria | Columnas | Dependencias funcionales |
|--------------|----------------|-----------------------|-----------------------|
| `cliente` | `id_cliente` | `nombre, codigo_nodo_domicilio` | `id_cliente → nombre, codigo_nodo_domicilio` |
| `nodo` | `codigo_nodo` | `nombre, tipo, codigo_postal` | `codigo_nodo → nombre, tipo, codigo_postal` |
| `pedido` | `folio` | `id_cliente, fecha_registro, estado, placa` | `folio → id_cliente, fecha_registro, estado, placa` |
| `paquete` | `numero_guia` | `folio, peso_kg, prioridad` | `numero_guia → folio, peso_kg, prioridad` |
| `vehiculo` | `placa` | `capacidad_kg, estado, codigo_nodo_base` | `placa → capacidad_kg, estado, codigo_nodo_base` |
| `conexion_vial` | `(codigo_origen, codigo_destino)` | `distancia_km, doble_sentido` | `(origen, destino) → distancia_km, doble_sentido` |

: Tablas en 3FN: sin dependencias transitivas. {#tbl:3fn}

### Esquema relacional y estructuras en memoria

La @tbl:esquema da el esquema resultante con sus tipos y, para cada tabla, la estructura de datos que la implementa hoy.

<!-- incluir: generado/esquema.md -->

La versión actual **no tiene base de datos** por una decisión de alcance: el proyecto integrador exige construir las
estructuras de datos desde cero y demostrar su complejidad, y el estado completo cabe en la memoria de una sesión de
demostración. Por eso cada tabla corresponde a una o varias estructuras propias, elegidas según la consulta que deben
resolver: el pedido vive en la estructura de la etapa en que está (buffer, montículo, pendientes de carga o vehículo), y
el paquete en una tabla hash para la búsqueda exacta y en un AVL para el listado ordenado, ambos por número de guía. El
esquema relacional de esta sección es el diseño de la persistencia que se agregaría al pasar a operación real
(sección 4.4).
