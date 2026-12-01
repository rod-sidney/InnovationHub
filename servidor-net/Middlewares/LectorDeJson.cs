// Middlewares/LectorDeJson.cs
// Lee el cuerpo JSON de cada petición antes de llegar a las rutas
// Es app.use(express.json({ limit: '1mb' })) de Express: corre en todas las peticiones, antes de revisar la sesión, así que un JSON mal escrito responde 400 aunque la ruta pida sesión.
// El cuerpo queda guardado en la petición y el controlador lo toma con CuerpoJson.Del(HttpContext).
public class LectorDeJson
{
    private readonly RequestDelegate siguiente;

    public LectorDeJson(RequestDelegate siguiente)
    {
        this.siguiente = siguiente;
    }

    public async Task InvokeAsync(HttpContext http)
    {
        // Items: un lugar para guardar datos que duran lo que dura la petición (como req.body)
        http.Items["cuerpo"] = await CuerpoJson.LeerAsync(http.Request);
        await siguiente(http);
    }
}
