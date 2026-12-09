# Conclusiones {.unnumbered}

El análisis del caso simulado mostró que los cinco problemas de la paquetería (priorización manual, búsqueda lenta de
guías, rutas sin optimizar, falta de trazabilidad y mala asignación de la carga) comparten una causa raíz: la
información vive en papel y en la memoria de las personas. El sistema propuesto responde a cada causa con un proceso y
una estructura de datos concretos, y los modelos lo hacen visible: el DFD ubica cada almacén de datos, el modelo de datos
normalizado elimina las redundancias de la hoja de control y los diagramas UML describen cómo colaboran los objetos que
lo implementan.

El enfoque mixto resultó adecuado. El análisis estructurado describió el negocio en términos que el personal entiende y
su balanceo entre niveles se pudo comprobar de forma automática; el modelado orientado a objetos describió el software
tal como está programado. La decisión de generar todos los diagramas desde archivos versionados y de verificarlos contra
el código permitió afirmar con evidencia que los modelos son consistentes con el sistema: 248 elementos verificados sin
faltantes<!-- fuente: salida de scripts/amsi/verificar_modelos.py -->.

Los siete objetivos específicos se cumplieron, uno de forma parcial: la usabilidad no se evaluó con usuarios. La
evaluación con ISO/IEC 25010 confirmó una calidad alta en seis de ocho características y señaló la seguridad como la
principal limitación de una versión local sin autenticación. El camino a una operación real pasa por la persistencia con
el esquema diseñado, la autenticación por rol y la validación de los modelos con personal de una paquetería real, para lo
cual los instrumentos del Anexo A están listos.
