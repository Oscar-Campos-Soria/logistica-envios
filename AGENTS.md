# AGENTS.md — Reglas permanentes del proyecto

Proyecto escolar (TecNM) de Estructura de Datos + Ingenieria de Software, evaluado con rubrica.
Todo agente (humano o IA) que modifique este repositorio DEBE cumplir estas reglas.

## 1. Estructuras de datos desde cero

- Todas las estructuras se implementan desde cero: nodos enlazados por referencias o arreglos propios.
- En `src/Logistica.Estructuras` y `src/Logistica.Servicios` (y en cualquier logica de estructuras o servicios)
  esta PROHIBIDO usar:
  `List<T>`, `Dictionary<,>`, `HashSet<T>`, `Queue<T>`, `Stack<T>`, `PriorityQueue<,>`,
  `SortedDictionary<,>`, `SortedSet<T>`, `SortedList<,>`, `LinkedList<T>`, `Array.Sort`, `List.Sort`,
  LINQ (`OrderBy`, `Where`, `Select`, `ToList`, ...) y cualquier coleccion de `System.Collections*`.
- Solo se permiten arreglos primitivos `T[]` y clases propias del proyecto.
- Se permiten las interfaces `IEnumerable<T>`, `IEnumerator<T>`, `IComparer<T>`, `IEqualityComparer<T>`
  y `Comparer<T>.Default` / `EqualityComparer<T>.Default` (no son colecciones).
- Excepcion: `tests/` y `src/Logistica.Benchmark` pueden usar colecciones nativas SOLO para comparar o verificar.
- La regla se refuerza con `Microsoft.CodeAnalysis.BannedApiAnalyzers` (error `RS0030`): un solo
  `BannedSymbols.txt` en la raiz, aplicado desde `Directory.Build.props` a todo `src/` excepto Benchmark.
  Nunca se elimina ni se debilita ese archivo, ni se suprime `RS0030` con `#pragma` o `NoWarn`.

## 2. Idioma y nombres

- Codigo, comentarios, mensajes y documentacion en espanol.
- Identificadores SIN acentos ni enie (`Anio`, `Direccion`, `NodoDistribucion`).
- Convenciones .NET: PascalCase para tipos/miembros publicos, `_camelCase` para campos privados,
  camelCase para locales/parametros, prefijo `I` en interfaces y `T` en parametros genericos.

## 3. Documentacion de complejidad

- Toda estructura y cada una de sus operaciones publicas lleva comentario XML (`/// <summary>`)
  que indique complejidad temporal y espacial (caso promedio y peor caso cuando difieran).

## 4. Manejo de errores

- Toda operacion invalida para el ESTADO de la estructura lanza una excepcion propia que hereda de
  `EstructuraDatosException` (p. ej. `EstructuraVaciaException`, `DesbordamientoException`,
  `ClaveDuplicadaException`, `ClaveNoEncontradaException`, `ElementoNoEncontradoException`), definida en
  `src/Logistica.Estructuras/Excepciones`. Nunca se devuelve `null` ni valores centinela para senalar error.
- Los ARGUMENTOS invalidos usan las excepciones estandar de .NET: `ArgumentOutOfRangeException`
  (indices, capacidades) y `ArgumentNullException`.
- Los metodos `Intentar...(out ...)` son la unica alternativa sin excepcion y devuelven `bool`.
- Las búsquedas por índice (Busqueda/) devuelven -1 si no encuentran; las estructuras nunca devuelven null/default como centinela.

## 5. Pruebas

- Cada estructura tiene pruebas xUnit obligatorias en `tests/Logistica.Tests`, incluyendo casos de borde
  (estructura vacia, un elemento, duplicados, limites de capacidad / redimensionamiento, entradas invalidas).
- Nomenclatura: `Metodo_Escenario_ResultadoEsperado`.

## 6. Build

- `dotnet build Logistica.slnx` debe terminar con 0 advertencias y 0 errores
  (`TreatWarningsAsErrors` esta activo en `Directory.Build.props`).
- `dotnet test Logistica.slnx` debe pasar completo antes de entregar cualquier cambio.

## 7. Control de versiones

- NUNCA hacer `git commit`, `git push` ni reescribir historial. El humano revisa y commitea.
- Los CSV de `benchmark/resultados/` si se versionan.
