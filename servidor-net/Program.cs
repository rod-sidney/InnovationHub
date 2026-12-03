// Program.cs
// Punto de entrada de la API de Innovation Hub en ASP.NET Core
// Hace lo mismo que app.js y server.js en Express: configura la aplicación (servicios, CORS, middlewares y rutas), comprueba la base de datos y se pone a escuchar en http://localhost:5000.
using Microsoft.EntityFrameworkCore;

// 1. El "constructor" de la aplicación: lee appsettings.json, User Secrets y las variables de entorno
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 2. Configuración propia: si falta un valor obligatorio, la API no arranca
Configuracion configuracion = Configuracion.Leer(builder.Configuration);
builder.Services.AddSingleton(configuracion);

// 3. Entity Framework Core: SQL Server con la cadena de User Secrets.
// AddDbContext hace el trabajo de Conexion.CrearContexto() de los laboratorios: en cada petición
// crea un contexto nuevo y se lo entrega a quien lo pida en su constructor (los servicios).
// SplitQuery: cuando una consulta trae varias listas (Include), EF las pide en consultas separadas
builder.Services.AddDbContext<InnovationHubContext>(opciones => opciones
    .UseSqlServer(configuracion.CadenaConexion,
        sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// 4. Los servicios: ASP.NET Core los crea y se los entrega al controlador que los pide en su
// constructor. AddScoped = uno por petición (usan el contexto); AddSingleton = uno para toda la API
builder.Services.AddSingleton<Tokens>();
builder.Services.AddScoped<AutenticacionServicio>();
builder.Services.AddScoped<CompetenciaServicio>();
builder.Services.AddScoped<UsuarioServicio>();
builder.Services.AddScoped<IniciativaServicio>();
builder.Services.AddScoped<EquipoServicio>();
builder.Services.AddScoped<SolicitudServicio>();
builder.Services.AddScoped<ProyectoServicio>();

// 5. Controladores: ASP.NET Core busca las clases que terminan en Controller y lee sus rutas
builder.Services.AddControllers()
    .AddJsonOptions(opciones => OpcionesJson.Aplicar(opciones.JsonSerializerOptions));

// 6. CORS: el navegador solo deja llamar a la API desde el origen del cliente React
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

// 7. Primero la base de datos (como server.js): si no hay conexión, no se atienden peticiones
using (IServiceScope alcance = app.Services.CreateScope())
{
    InnovationHubContext contexto = alcance.ServiceProvider.GetRequiredService<InnovationHubContext>();
    if (!await contexto.Database.CanConnectAsync())
    {
        Console.Error.WriteLine("No se pudo conectar con la base de datos InnovationHub. Revise que SQL Server " +
            "esté encendido, que ejecutó los scripts de servidor-net/sql y la cadena de conexión de User Secrets.");
        Environment.ExitCode = 1;
        return;
    }
    Console.WriteLine("Conectado a SQL Server");
}

// 8. La cadena de middlewares, en orden (como los app.use de Express)
app.UseCors();                              // primero, para que también los errores lleven CORS
app.UseMiddleware<ManejoDeErrores>();       // envuelve todo lo que viene después
app.UseMiddleware<LectorDeJson>();          // lee el cuerpo JSON (como express.json)
app.MapControllers();                       // las rutas de los controladores
app.MapFallback("{*ruta}", ManejoDeErrores.RutaNoEncontradaAsync);   // si ninguna coincidió: 404

app.Run();