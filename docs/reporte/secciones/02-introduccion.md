# Introducción

## Contexto

La logística de última milla, el tramo final que lleva un paquete del almacén al domicilio del cliente, concentra
buena parte del costo de una operación de paquetería. En una ciudad mediana como Monclova, Coahuila, una empresa local
compite con servicios nacionales: debe atender primero lo urgente, aprovechar la capacidad de cada vehículo y recorrer
la menor distancia posible en una red urbana que combina avenidas de doble sentido con calles de un solo sentido.

Estas necesidades corresponden de forma directa a problemas clásicos de estructuras de datos. Atender por urgencia es
el problema de la cola de prioridad. Deshacer una operación es el de la pila. Recibir en orden de llegada es el de la
cola FIFO. Encontrar una guía entre decenas de miles es el de la tabla hash y el árbol de búsqueda balanceado. Y la ruta
más corta es el problema de caminos mínimos en un grafo ponderado.

## Problema

La empresa necesita un sistema que:

1. reciba los pedidos en orden de llegada, con un buffer de capacidad fija que aplique contrapresión o con uno sin
   límite;
2. los despache por urgencia (Express antes que Estándar y, a igual prioridad, el más antiguo) y permita cancelarlos;
3. los cargue en vehículos de distinta capacidad sin exceder su peso y sin que un pedido menos urgente adelante a uno
   más urgente;
4. calcule la ruta mínima entre dos puntos de la red y planifique el recorrido de cada vehículo;
5. cierre el ciclo de reparto: salida a ruta, entrega confirmada o fallida y regreso a la base;
6. localice cualquier guía al instante, la liste en orden y consulte rangos;
7. registre cada operación en una bitácora y permita deshacerla y rehacerla.

## Objetivo general

Diseñar, implementar y verificar una plataforma de administración de envíos, almacén, despacho priorizado
y ruteo óptimo, con interfaz de consola y versión web local, construida sobre estructuras de datos implementadas desde
cero, cuya eficiencia se demuestre de forma
teórica (análisis de complejidad) y empírica (banco de pruebas con 10,000 a 100,000 registros).

## Objetivos específicos

Cada objetivo corresponde a una fase del proyecto integrador:

1. **Viabilidad:** delimitar el problema y fijar las reglas técnicas del proyecto (estructuras propias, analizador que
   prohíbe las colecciones nativas, 0 advertencias de compilación).
2. **Arquitectura y TDAs:** definir los contratos de los tipos abstractos de datos e implementarlos desde cero
   (lineales, montículo, tabla hash, árboles, búsquedas y grafo).
3. **Despacho priorizado y auditoría:** modelar el dominio con una máquina de estados y construir la recepción, el
   despacho por prioridad y la auditoría con deshacer y rehacer.
4. **Catálogo e indexación:** indexar las guías con una tabla hash para la búsqueda exacta y un árbol AVL para el orden
   y los rangos.
5. **Red logística y ruteo:** representar la red como grafo ponderado, calcular rutas mínimas con Dijkstra, asignar la
   carga con best-fit y cerrar el ciclo de reparto.
6. **Ordenamiento masivo y benchmark:** implementar los algoritmos de ordenamiento y medir empíricamente todas las
   estructuras contra su complejidad teórica.
7. **Pruebas, refactorización y cierre:** verificar con pruebas automatizadas, refactorizar con criterios de código
   limpio sin cambiar el comportamiento y documentar el sistema.

Se agregó una fase extra, no prevista al inicio: la **versión web (W1 y W2)**, que presenta las mismas funciones de
forma visual (montículo, Dijkstra y pilas animados) sin duplicar la lógica de los servicios.

## Alcance y limitaciones

- **Alcance:** la plataforma completa con dos capas de presentación sobre los mismos servicios: la consola, con menús
  por módulo y una demostración guiada reproducible (`--demo`), y la versión web local (`src/Logistica.Web`, en
  `http://localhost:5080`, sin internet). Incluye también el banco de pruebas empírico y 1063 pruebas automatizadas,
  todas correctas<!-- fuente: docs/reporte/fuentes/pruebas.txt -->.
- **Interfaces y persistencia:** la versión web es local, sin autenticación ni servidor público, y no hay persistencia
  en base de datos; el estado vive en memoria durante la sesión.
- **Red de demostración ficticia:** la red logística es un ejemplo de 18 nodos (2 almacenes, 4 centros de acopio y 12
  domicilios) con nombres genéricos y distancias de 0.5 a 25 km<!-- fuente: src/Logistica.Servicios/Ruteo/RedEjemplo.cs -->;
  no corresponde a calles reales de la ciudad.
- **Datos sintéticos:** los clientes, pedidos y paquetes los genera un generador con semilla fija, de modo que la
  demostración y las mediciones son reproducibles.
- **Escenario económico hipotético:** el análisis de costo y beneficio del bloque de Ingeniería de Software usa un
  escenario supuesto, no datos de una empresa real.
- **Integrantes:** La guía contempla equipos de dos integrantes; este proyecto se desarrolló de forma individual y el alumno asumió las responsabilidades de los roles A y B.

## Organización del documento

- **Bloque de Ingeniería de Software (secciones 3 a 9):** viabilidad, costo y beneficio, riesgos, cronograma,
  requerimientos, modelado UML y diseño de pruebas.
- **Bloque de Estructura de Datos (sección 10):** justificación de cada estructura, manejo de la memoria dinámica,
  análisis de complejidad, trazas de los algoritmos, ordenamiento, banco de pruebas empírico y verificación.
- **Cierre (secciones 11 y 12):** conclusiones y referencias.
