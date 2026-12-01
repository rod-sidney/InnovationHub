// Middlewares/ManejoDeErrores.cs
// Arma las respuestas de error con la forma uniforme del contrato:
// { "error": { "status", "code", "message", "details" } }
// Es el mismo trabajo de middlewares/errores.js en Express:
// un middleware que envuelve a todos los demás y atrapa cualquier error que se lance en un controlador, un servicio o una validación.
using System.Text.Json;

public class ManejoDeErrores
{
    // El siguiente paso de la cadena de middlewares (en Express era next)
    private readonly RequestDelegate siguiente;

    public ManejoDeErrores(RequestDelegate siguiente)
    {
        this.siguiente = siguiente;
    }

    // ASP.NET Core llama a InvokeAsync en cada petición
    public async Task InvokeAsync(HttpContext http)
    {
        try
        {
            await siguiente(http);
        }
        catch (ErrorApi error)
        {
            // Errores previstos: los lanzan las validaciones y los servicios
            await ResponderAsync(http, error.Status, error.Codigo, error.Message, error.Detalles);
        }
        catch (Exception error)
        {
            // Cualquier otro error es inesperado: el detalle queda en la consola del servidor, pero la
            // respuesta no muestra trazas ni mensajes internos de la base de datos
            Console.Error.WriteLine(error);
            await ResponderAsync(http, 500, "INTERNAL_ERROR", "Ocurrió un error inesperado en el servidor.", null);
        }
    }

    // Cuando ninguna ruta coincidió con el verbo y la dirección de la petición (MapFallback en Program.cs)
    public static Task RutaNoEncontradaAsync(HttpContext http)
    {
        string mensaje = $"La ruta {http.Request.Method} {http.Request.Path} no existe en la API.";
        return ResponderAsync(http, 404, "ROUTE_NOT_FOUND", mensaje, null);
    }

    public static async Task ResponderAsync(HttpContext http, int status, string codigo, string mensaje,
        List<DetalleError>? detalles)
    {
        // Si la respuesta ya empezó a enviarse, no se puede cambiar
        if (http.Response.HasStarted)
        {
            return;
        }

        RespuestaErrorDto respuesta = new RespuestaErrorDto(
            new ErrorDto(status, codigo, mensaje, detalles ?? new List<DetalleError>()));

        http.Response.StatusCode = status;
        http.Response.ContentType = "application/json; charset=utf-8";
        await http.Response.WriteAsync(JsonSerializer.Serialize(respuesta, OpcionesJson.Web));
    }
}
