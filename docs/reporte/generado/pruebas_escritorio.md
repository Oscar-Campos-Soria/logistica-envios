<!-- Generado por scripts/reporte/pruebas_escritorio.py: esperado = docs/reporte/datos/escritorio_esperado.json; obtenido = docs/reporte/diagramas/pruebas_escritorio.json (codigo real). No editar a mano. -->

### Cola de prioridad (montículo de despacho)

| Folio | Prioridad | Hora de registro |
|------:|----------|------:|
| 1 | Estándar | 08:00 |
| 2 | Express | 08:05 |
| 3 | Estándar | 08:10 |
| 4 | Express | 08:15 |
| 5 | Estándar | 08:20 |
| 6 | Express | 08:25 |

: Pedidos de la prueba de escritorio de la cola de prioridad (en negritas, los Express). {#tbl:escritorio-pedidos}

| Paso | Operación | Comparación o intercambio | i | j | Esperado a mano | Obtenido por el programa | ¿Coincide? |
|-------:|-------------|------------------------------|---:|---:|----------------|----------------|----------|
| 1 | Encolar 1 | sin pasos: queda en la raíz | — | — | [1] | [1] | Sí |
| 2 | Encolar 2 | Comparar(1, 0): hijo 1 contra su padre ⌊(1−1)/2⌋ = 0 | 1 | 0 | [1, **2**] | [1, **2**] | Sí |
| 3 |  | Intercambiar(1, 0): sube: 1 ↔ 0 | 1 | 0 | [**2**, 1] | [**2**, 1] | Sí |
| 4 | Encolar 3 | Comparar(2, 0): hijo 2 contra su padre ⌊(2−1)/2⌋ = 0 | 2 | 0 | [**2**, 1, 3] | [**2**, 1, 3] | Sí |
| 5 | Encolar 4 | Comparar(3, 1): hijo 3 contra su padre ⌊(3−1)/2⌋ = 1 | 3 | 1 | [**2**, 1, 3, **4**] | [**2**, 1, 3, **4**] | Sí |
| 6 |  | Intercambiar(3, 1): sube: 3 ↔ 1 | 3 | 1 | [**2**, **4**, 3, 1] | [**2**, **4**, 3, 1] | Sí |
| 7 |  | Comparar(1, 0): hijo 1 contra su padre ⌊(1−1)/2⌋ = 0 | 1 | 0 | [**2**, **4**, 3, 1] | [**2**, **4**, 3, 1] | Sí |
| 8 | Encolar 5 | Comparar(4, 1): hijo 4 contra su padre ⌊(4−1)/2⌋ = 1 | 4 | 1 | [**2**, **4**, 3, 1, 5] | [**2**, **4**, 3, 1, 5] | Sí |
| 9 | Encolar 6 | Comparar(5, 2): hijo 5 contra su padre ⌊(5−1)/2⌋ = 2 | 5 | 2 | [**2**, **4**, 3, 1, 5, **6**] | [**2**, **4**, 3, 1, 5, **6**] | Sí |
| 10 |  | Intercambiar(5, 2): sube: 5 ↔ 2 | 5 | 2 | [**2**, **4**, **6**, 1, 5, 3] | [**2**, **4**, **6**, 1, 5, 3] | Sí |
| 11 |  | Comparar(2, 0): hijo 2 contra su padre ⌊(2−1)/2⌋ = 0 | 2 | 0 | [**2**, **4**, **6**, 1, 5, 3] | [**2**, **4**, **6**, 1, 5, 3] | Sí |
| 12 | Desencolar → 2 | Intercambiar(0, 5): raíz ↔ último (5); se retira la raíz | 0 | 5 | [3, **4**, **6**, 1, 5] | [3, **4**, **6**, 1, 5] | Sí |
| 13 |  | Comparar(2, 1): hijo derecho 2 contra hijo izquierdo 1 | 2 | 1 | [3, **4**, **6**, 1, 5] | [3, **4**, **6**, 1, 5] | Sí |
| 14 |  | Comparar(0, 1): nodo 0 contra su hijo menor 1 | 0 | 1 | [3, **4**, **6**, 1, 5] | [3, **4**, **6**, 1, 5] | Sí |
| 15 |  | Intercambiar(0, 1): baja: 0 ↔ 1 | 0 | 1 | [**4**, 3, **6**, 1, 5] | [**4**, 3, **6**, 1, 5] | Sí |
| 16 |  | Comparar(4, 3): hijo derecho 4 contra hijo izquierdo 3 | 4 | 3 | [**4**, 3, **6**, 1, 5] | [**4**, 3, **6**, 1, 5] | Sí |
| 17 |  | Comparar(1, 3): nodo 1 contra su hijo menor 3 | 1 | 3 | [**4**, 3, **6**, 1, 5] | [**4**, 3, **6**, 1, 5] | Sí |
| 18 |  | Intercambiar(1, 3): baja: 1 ↔ 3 | 1 | 3 | [**4**, 1, **6**, 3, 5] | [**4**, 1, **6**, 3, 5] | Sí |
| 19 | Desencolar → 4 | Intercambiar(0, 4): raíz ↔ último (4); se retira la raíz | 0 | 4 | [5, 1, **6**, 3] | [5, 1, **6**, 3] | Sí |
| 20 |  | Comparar(2, 1): hijo derecho 2 contra hijo izquierdo 1 | 2 | 1 | [5, 1, **6**, 3] | [5, 1, **6**, 3] | Sí |
| 21 |  | Comparar(0, 2): nodo 0 contra su hijo menor 2 | 0 | 2 | [5, 1, **6**, 3] | [5, 1, **6**, 3] | Sí |
| 22 |  | Intercambiar(0, 2): baja: 0 ↔ 2 | 0 | 2 | [**6**, 1, 5, 3] | [**6**, 1, 5, 3] | Sí |
| 23 | Desencolar → 6 | Intercambiar(0, 3): raíz ↔ último (3); se retira la raíz | 0 | 3 | [3, 1, 5] | [3, 1, 5] | Sí |
| 24 |  | Comparar(2, 1): hijo derecho 2 contra hijo izquierdo 1 | 2 | 1 | [3, 1, 5] | [3, 1, 5] | Sí |
| 25 |  | Comparar(0, 1): nodo 0 contra su hijo menor 1 | 0 | 1 | [3, 1, 5] | [3, 1, 5] | Sí |
| 26 |  | Intercambiar(0, 1): baja: 0 ↔ 1 | 0 | 1 | [1, 3, 5] | [1, 3, 5] | Sí |

: Prueba de escritorio de la cola de prioridad: arreglo del montículo después de cada paso (i = posición que se mueve; j = su padre al encolar o el hijo comparado al desencolar). {#tbl:escritorio-monticulo}

### Pila de auditoría (deshacer y rehacer)

| Paso | Operación | Cima | Deshacer (cima → fondo) | Rehacer (cima → fondo) | Esperado a mano | Obtenido por el programa | ¿Coincide? |
|-------:|----------------|-------|----------------|-------------|-------------|-------------|----------|
| 1 | Ejecutar A | A | A | — | se apila | se apila | Sí |
| 2 | Ejecutar B | B | B, A | — | se apila | se apila | Sí |
| 3 | Ejecutar C | C | C, B, A | — | se apila | se apila | Sí |
| 4 | Ejecutar D | D | D, C, B, A | — | se apila | se apila | Sí |
| 5 | Deshacer | C | C, B, A | D | D | D | Sí |
| 6 | Deshacer | B | B, A | C, D | C | C | Sí |
| 7 | Rehacer | C | C, B, A | D | C | C | Sí |
| 8 | Ejecutar E (nueva) | E | E, C, B, A | — | se apila | se apila | Sí |

: Prueba de escritorio de las pilas de la auditoría (ServicioAuditoria real). El resultado de deshacer o rehacer es la operación que se mueve de pila. {#tbl:escritorio-pila}

### Cola circular del buffer estático

| Paso | Operación | Arreglo [0, 1, 2, 3, 4] | Frente | Final | Contar | Esperado a mano | Obtenido por el programa | ¿Coincide? |
|-------:|-------------|--------------------|--------:|-------:|--------:|-------------|-------------|----------|
| 1 | Encolar P1 | [P1, ·, ·, ·, ·] | 0 | 1 | 1 | ok | ok | Sí |
| 2 | Encolar P2 | [P1, P2, ·, ·, ·] | 0 | 2 | 2 | ok | ok | Sí |
| 3 | Encolar P3 | [P1, P2, P3, ·, ·] | 0 | 3 | 3 | ok | ok | Sí |
| 4 | Encolar P4 | [P1, P2, P3, P4, ·] | 0 | 4 | 4 | ok | ok | Sí |
| 5 | Encolar P5 | [P1, P2, P3, P4, P5] | 0 | 0 | 5 | ok | ok | Sí |
| 6 | Desencolar | [·, P2, P3, P4, P5] | 1 | 0 | 4 | P1 | P1 | Sí |
| 7 | Desencolar | [·, ·, P3, P4, P5] | 2 | 0 | 3 | P2 | P2 | Sí |
| 8 | Encolar P6 | [P6, ·, P3, P4, P5] | 2 | 1 | 4 | ok | ok | Sí |
| 9 | Encolar P7 | [P6, P7, P3, P4, P5] | 2 | 2 | 5 | ok | ok | Sí |
| 10 | Encolar P8 | [P6, P7, P3, P4, P5] | 2 | 2 | 5 | DesbordamientoException | DesbordamientoException | Sí |

: Prueba de escritorio de la cola circular del buffer estático (capacidad 5); «·» es una casilla libre y final es la casilla donde se escribirá el siguiente. {#tbl:escritorio-cola}
