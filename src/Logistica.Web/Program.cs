using Logistica.Web.Api;
using Logistica.Web.Sesion;

// Version web local: API minima de ASP.NET Core + archivos estaticos (HTML, CSS y JavaScript sin dependencias externas).
// Escucha SOLO en la interfaz de bucle local (localhost), sin HTTPS ni autenticacion: no se publica en internet.
const string Direccion = "http://localhost:5080";

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Direccion);
builder.Services.AddSingleton<SesionDemo>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorExcepciones>();

WebApplication app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapearSesion();
app.MapearDashboard();
app.MapearDespacho();
app.MapearAuditoria();
app.MapearRed();
app.MapearFlota();
app.MapearReparto();
app.MapearClientes();
app.MapearPedidos();
app.Lifetime.ApplicationStarted.Register(() => Console.WriteLine($"Logistica web lista en {Direccion} (solo esta computadora). Ctrl+C para detener."));
app.Run();

/// <summary>Punto de entrada de la version web (publico y parcial para las pruebas de integracion).</summary>
public partial class Program;
