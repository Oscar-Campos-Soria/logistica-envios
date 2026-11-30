using Logistica.Benchmark;

// Banco de pruebas empirico. Mediciones validas solo en Release:
//   dotnet run -c Release --project src/Logistica.Benchmark -- --escenario todos
//   dotnet run -c Release --project src/Logistica.Benchmark -- --rapido --repeticiones 2 --salida /tmp/x
return Banco.Ejecutar(args, Console.Out);
