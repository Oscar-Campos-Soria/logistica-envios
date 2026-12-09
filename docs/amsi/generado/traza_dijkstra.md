<!-- Generado por scripts/amsi/tablas.py. No editar a mano. -->

```text
--- 7. Ruta ALM-01 -> DOM-07 con traza de Dijkstra (grafo) ---
Dijkstra desde 'ALM-01'
Paso | Extraido | Dist | Relajaciones
-----+----------+------+-------------
   1 | ALM-01   |    0 | ALM-02: inf -> 25 (mejora); ACO-01: inf -> 8.5 (mejora);
        ACO-02: inf -> 12 (mejora)
   2 | ACO-01   |  8.5 | ACO-02: 12 -> 14.5 (no); ACO-04: inf -> 26.5 (mejora);
        DOM-01: inf -> 10.5 (mejora); DOM-02: inf -> 12 (mejora)
   3 | DOM-01   | 10.5 | DOM-02: 12 -> 11.7 (mejora)
   4 | DOM-02   | 11.7 | (sin vecinos por visitar)
   5 | ACO-02   |   12 | ACO-03: inf -> 19.5 (mejora);
        DOM-03: inf -> 14.8 (mejora); DOM-04: inf -> 16.1 (mejora)
   6 | DOM-03   | 14.8 | DOM-04: 16.1 -> 15.8 (mejora)
   7 | DOM-04   | 15.8 | (sin vecinos por visitar)
   8 | ACO-03   | 19.5 | ALM-02: 25 -> 28.5 (no); ACO-04: 26.5 -> 24.5 (mejora);
        DOM-05: inf -> 22.5 (mejora); DOM-06: inf -> 21.7 (mejora)
   9 | DOM-06   | 21.7 | (sin vecinos por visitar)
  10 | DOM-05   | 22.5 | DOM-07: inf -> 24 (mejora)
  11 | DOM-07   |   24 | ALM-02: 25 -> 38 (no)
  12 | ACO-04   | 24.5 | ALM-02: 25 -> 36 (no); DOM-08: inf -> 27.1 (mejora);
        DOM-09: inf -> 27.8 (mejora)
  13 | ALM-02   |   25 | (sin vecinos por visitar)
  14 | DOM-08   | 27.1 | DOM-10: inf -> 27.6 (mejora)
  15 | DOM-10   | 27.6 | DOM-11: inf -> 28.4 (mejora)
  16 | DOM-09   | 27.8 | (sin vecinos por visitar)
  17 | DOM-11   | 28.4 | (sin vecinos por visitar)
Entradas obsoletas descartadas (eliminacion perezosa): 3

Ruta ALM-01 -> DOM-07: 24.0 km
   1. ALM-01 (Almacen Central Norte) -> ACO-02 (Acopio Colonia Norte): 12.0 km,
        acumulado 12.0 km
   2. ACO-02 (Acopio Colonia Norte) -> ACO-03 (Acopio Zona Industrial): 7.5 km,
        acumulado 19.5 km
   3. ACO-03 (Acopio Zona Industrial) -> DOM-05 (Domicilio Industrial 1): 3.0 km,
        acumulado 22.5 km
   4. DOM-05 (Domicilio Industrial 1) -> DOM-07 (Domicilio Industrial 3): 1.5 km,
        acumulado 24.0 km
```
