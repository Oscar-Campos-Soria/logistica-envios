## Marco legal

Esta sección describe obligaciones generales con su fuente; no constituye asesoría legal.

**Protección de datos personales.** La ley vigente es la Ley Federal de Protección de Datos Personales en Posesión de
los Particulares, publicada en el Diario Oficial de la Federación el 20 de marzo de 2025 y reformada por última vez el
14 de noviembre de 2025 (Cámara de Diputados, 2025b). El sistema trata datos personales de los clientes (nombre y
domicilio), por lo que, al operar con datos reales, el responsable debería:

- observar los principios de licitud, finalidad, lealtad, consentimiento, calidad, proporcionalidad, información y
  responsabilidad (artículo 5);
- poner a disposición de los titulares un **aviso de privacidad** con la identidad del responsable, las **finalidades**
  del tratamiento (aquí, la entrega de los envíos) y los medios para ejercer sus derechos (artículos 14 a 16);
- establecer **medidas de seguridad** administrativas, técnicas y físicas que protejan los datos contra daño, pérdida,
  alteración, destrucción o uso no autorizado (artículo 18);
- atender los **derechos ARCO** de acceso, rectificación, cancelación y oposición (artículo 21 y siguientes).

La versión actual del sistema solo usa datos ficticios generados con una semilla fija
(`src/Logistica.Servicios/Simulacion/GeneradorDatos.cs`), guarda el estado en memoria y la web escucha únicamente en
`localhost`. Antes de usar datos reales harían falta el aviso de privacidad, controles de acceso (la versión actual no
tiene autenticación) y una política de conservación y borrado.

**Comercio electrónico.** El Código de Comercio, con última reforma publicada el 14 de noviembre de 2025, regula en su
título «Del Comercio Electrónico» (artículos 89 y siguientes) los mensajes de datos y su equivalencia funcional con los
documentos en papel (Cámara de Diputados, 2025a). La bitácora del sistema es un registro de este tipo; para tener valor
probatorio en un caso real requeriría conservarse de forma íntegra y accesible, lo que exige persistencia, que la
versión actual no tiene.

**Propiedad intelectual del software.** La Ley Federal del Derecho de Autor, con última reforma publicada el 14 de mayo
de 2026, define el programa de computación (artículo 101) y lo protege en los mismos términos que las obras literarias,
en código fuente y en código objeto (artículo 102); salvo pacto en contrario, los derechos patrimoniales del software
creado por empleados en el ejercicio de sus funciones corresponden al empleador (artículo 103) (Cámara de Diputados,
2026). En este proyecto académico el autor del código es el alumno.

**Licencias del software usado.** Todas las herramientas son de código abierto y ninguna se redistribuye con el sistema
(@tbl:licencias).

| Componente | Licencia | Uso |
|---------------------------------------------|-----------|-----------|
| .NET (runtime y SDK) y ASP.NET Core | MIT | Ejecución del sistema |
| xUnit | Apache 2.0 | Pruebas |
| coverlet, Microsoft.NET.Test.Sdk, Microsoft.AspNetCore.Mvc.Testing | MIT | Pruebas |
| Microsoft.CodeAnalysis.BannedApiAnalyzers | MIT | Análisis al compilar |
| PlantUML | LGPL versión 3 o posterior (paquete de Fedora) | Diagramas UML de este documento |
| Graphviz | Eclipse Public License 2.0 | Diagramas de este documento |
| matplotlib | Licencia de Matplotlib (basada en la PSF) | Gráficas de este documento |
| pandoc | GPL versión 2 o posterior | Generación del documento |
| LibreOffice | Mozilla Public License 2.0 | Conversión a PDF |

: Licencias de las dependencias y herramientas. {#tbl:licencias}
