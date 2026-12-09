<!-- Generado por scripts/amsi/tablas.py. No editar a mano. -->

| Tabla | Columnas (PK en negritas, FK marcadas) | Estructura en memoria que la implementa hoy |
|-----------|------------------------------|------------------------|
| cliente | **id_cliente** INTEGER; nombre VARCHAR(100); codigo_nodo_domicilio VARCHAR(6) (FK → nodo) | TablaHash<int, Cliente> + ArregloDinamico<Cliente> (ServicioClientes) |
| nodo | **codigo_nodo** VARCHAR(6); nombre VARCHAR(60); tipo VARCHAR(15); codigo_postal CHAR(5) | TablaHash<string, NodoDistribucion> + vértices del GrafoPonderado (RedLogistica) |
| conexion_vial | **codigo_origen** VARCHAR(6) (FK → nodo); **codigo_destino** VARCHAR(6) (FK → nodo); distancia_km DECIMAL(7,2); doble_sentido BOOLEAN | aristas de la lista de adyacencia del GrafoPonderado<string> |
| pedido | **folio** BIGINT; id_cliente INTEGER (FK → cliente); fecha_registro TIMESTAMP; estado VARCHAR(20); placa VARCHAR(9) (FK → vehículo) | buffer (ColaCircular o ColaEnlazada), ColaPrioridad, ListaEnlazada de pendientes de carga, TablaHash de activos y carga del Vehículo |
| paquete | **numero_guia** VARCHAR(15); folio BIGINT (FK → pedido); peso_kg DECIMAL(7,2); prioridad VARCHAR(8) | TablaHash<string, Paquete> + ArbolAvl<string, Paquete> por número de guía (ServicioCatalogo) |
| vehículo | **placa** VARCHAR(9); capacidad_kg DECIMAL(8,2); estado VARCHAR(7); codigo_nodo_base VARCHAR(6) (FK → nodo) | TablaHash<string, Vehículo> + ArregloDinamico<Vehículo> (ServicioFlota) |

: Esquema relacional en 3FN y la estructura de datos que implementa cada tabla en la versión actual. {#tbl:esquema}
