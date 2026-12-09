# Resumen {.unnumbered}

Este documento analiza y modela el sistema de información de una paquetería local de Monclova, Coahuila, planteada
como **caso simulado** con fines académicos, y lo contrasta con un sistema de gestión logística que ya se construyó en
C# sobre .NET 10 (consola y web local). El trabajo sigue las cuatro fases de la asignatura. En la **fundamentación** se
diagnostica el proceso manual de envíos con un árbol de problemas, un diagrama de Ishikawa y un análisis FODA, se
diseñan los instrumentos de recolección y se exponen los marcos teórico, conceptual, contextual y legal. En la
**planeación** se fijan objetivos SMART, la justificación, el alcance, la metodología mixta (estructurada para procesos y
datos, orientada a objetos para el diseño), la factibilidad, los recursos, el plan de actividades con su ruta crítica y
la gestión de riesgos. En la **ejecución** se construyen los modelos: procesos actual y propuesto, especificación de
requisitos conforme a IEEE 830, diagramas de flujo de datos en notación Gane-Sarson con su diccionario de datos y sus
especificaciones de proceso, modelos entidad-relación de Chen y de pata de gallo con su normalización hasta la tercera
forma normal, y modelos UML 2.5 de casos de uso, clases, secuencia, actividades, estados, componentes y despliegue. En la
**evaluación** se verifica con un script que cada clase, método, endpoint, estado y flujo citado en los modelos existe
en el código, se traza cada requisito hasta su prueba, se valora la calidad con ISO/IEC 25010 y se reflexiona sobre lo
aprendido.

Los resultados muestran consistencia completa entre modelos y código: el verificador comprueba 248 elementos sin
faltantes<!-- fuente: salida de scripts/amsi/verificar_modelos.py -->, las 1088 pruebas automatizadas del sistema pasan y
la cobertura es de 96.8 % de líneas<!-- fuente: docs/reporte/fuentes/pruebas.txt y cobertura.txt -->. El escenario
económico simulado arroja un valor presente neto de 43,076.37 MXN a 12 meses y una recuperación en 1.6
meses<!-- fuente: docs/reporte/fuentes/costo_beneficio.txt -->, cifras que dependen de supuestos declarados.

**Palabras clave:** análisis de sistemas, modelado UML, diagrama de flujo de datos, modelo entidad-relación,
normalización, IEEE 830, ISO/IEC 25010, logística de última milla.
