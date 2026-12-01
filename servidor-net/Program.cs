// Program.cs
// Punto de entrada de la API de Innovation Hub en ASP.NET Core
// Hace lo mismo que app.js y server.js en Express: configura la aplicación (servicios, CORS, middlewares y rutas) y la pone a escuchar en http://localhost:5000.

// 1. El "constructor" de la aplicación: lee appsettings.json, User Secrets y las variables de entorno
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 2. Configuración propia: si falta un valor obligatorio, la API no arranca
Configuracion configuracion = Configuracion.Leer(builder.Configuration);
builder.Services.AddSingleton(configuracion);

// 3. Controladores: ASP.NET Core busca las clases que terminan en Controller y lee sus rutas
builder.Services.AddControllers()
    .AddJsonOptions(opciones => OpcionesJson.Aplicar(opciones.JsonSerializerOptions));

// 4. CORS: el navegador solo deja llamar a la API desde el origen del cliente React
builder.Services.AddCors(opciones =>
{
    opciones.AddDefaultPolicy(politica => politica
        .WithOrigins(configuracion.OrigenCliente)
        .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
        .WithHeaders("Content-Type", "Authorization"));
});

// No anunciar en las respuestas qué servidor web se usa (encabezado Server: Kestrel)
builder.WebHost.ConfigureKestrel(opciones => opciones.AddServerHeader = false);

WebApplication app = builder.Build();

// 5. La cadena de middlewares, en orden (como los app.use de Express)
app.UseCors();                              // primero, para que también los errores lleven CORS
app.UseMiddleware<ManejoDeErrores>();       // envuelve todo lo que viene después
app.MapControllers();                       // las rutas de los controladores
app.MapFallback("{*ruta}", ManejoDeErrores.RutaNoEncontradaAsync);   // si ninguna coincidió: 404

app.Run();