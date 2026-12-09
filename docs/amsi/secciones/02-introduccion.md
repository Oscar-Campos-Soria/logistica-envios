# Introducción {.unnumbered}

El análisis y modelado de sistemas de información busca comprender una organización antes de construir o cambiar su
sistema: qué procesos realiza, qué datos usa, quién interviene y qué reglas gobiernan cada decisión (Kendall y Kendall,
2011). Un buen modelo permite discutir el sistema con los usuarios, detectar inconsistencias antes de programar y
verificar después que lo construido corresponde a lo acordado.

El caso de estudio es una paquetería local de Monclova, Coahuila. La organización, sus procesos y su problemática son un
**caso simulado** con fines académicos: no se recabaron datos de una empresa real y ninguna cifra del diagnóstico
proviene de una encuesta. La problemática se toma de la guía del proyecto integrador de la carrera y del análisis del
proceso típico de una paquetería pequeña: la priorización manual de los pedidos, la búsqueda lenta de guías, las rutas
sin optimizar, la falta de trazabilidad y de reversibilidad de los errores y la mala asignación de la carga.

A diferencia de un análisis previo a la construcción, en este trabajo el sistema propuesto ya existe: es una plataforma
de gestión logística en C# sobre .NET 10, con una aplicación de consola y una versión web local, organizada en siete
proyectos. Esto permite algo poco frecuente en un documento de análisis: comprobar de forma automática que cada modelo
es consistente con el código real. Los diagramas no se dibujan a mano; se generan con PlantUML, Graphviz y matplotlib
desde archivos versionados, y un script verifica que todo nombre que aparece en ellos existe en el sistema.

El documento se organiza en las cuatro fases de la asignatura. La **fundamentación** (sección 1) diagnostica la
situación y expone los marcos teórico, conceptual, contextual y legal. La **planeación** (sección 2) define objetivos,
justificación, alcance, metodología, factibilidad, recursos, plan de actividades y riesgos. La **ejecución** (sección 3)
construye los modelos del negocio, de requisitos, de procesos, de datos y orientados a objetos, el diseño de la interfaz
y la validación del modelo. La **evaluación** (sección 4) verifica la consistencia y la trazabilidad, valora la calidad
y reflexiona sobre el aprendizaje. Al final están las conclusiones, las referencias y los anexos con los instrumentos
de recolección.
