using Logistica.Consola.Arranque;
using Logistica.Consola.EntradaSalida;

// Punto de entrada. Toda la logica de arranque vive en Aplicacion para poder probarla con una consola falsa.
//   dotnet run --project src/Logistica.Consola                         -> menu interactivo
//   dotnet run --project src/Logistica.Consola -- --demo               -> demostracion guiada
//   dotnet run --project src/Logistica.Consola -- --demo --sin-pausa   -> demostracion sin pausas
//   dotnet run --project src/Logistica.Consola -- --semilla 7          -> otra semilla de datos
return Aplicacion.Ejecutar(args, new ConsolaSistema());
