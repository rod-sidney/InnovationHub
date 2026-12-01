// Middlewares/Autenticacion.cs
// Identifica al usuario de cada petición con el encabezado
// Authorization: Bearer <token>. Es middlewares/autenticacion.js del servidor de Express.
// El token es un JWT: se revisa la firma y el vencimiento, que no esté en la lista de tokens revocados (sesión cerrada) y que su usuario exista.
// Si todo está bien, el usuario queda guardado en la petición para que los controladores y los servicios sepan quién la hace.

// En Express, requerirSesion se escribía en la ruta: rutas.post('/logout', requerirSesion, cerrarSesion).
// En ASP.NET Core se escribe como atributo sobre el método del controlador: [RequerirSesion].
// Un atributo que implementa IAsyncActionFilter corre antes que el método, igual que un middleware de ruta: si lanza un ErrorApi, el método no se ejecuta y ManejoDeErrores responde.
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

// Una sesión válida: el usuario y los datos de su token
public record SesionLeida(Usuario Usuario, DatosToken Token);

public static class Sesion
{
    // Devuelve el usuario y los datos del token si la petición trae un token válido, o null si no
    private static async Task<SesionLeida?> LeerAsync(HttpContext http)
    {
        string encabezado = http.Request.Headers.Authorization.ToString();
        string[] partes = encabezado.Split(' ');
        if (partes[0] != "Bearer" || partes.Length < 2 || partes[1] == "")
        {
            return null;
        }

        // Los servicios se piden a ASP.NET Core (los mismos que reciben los controladores)
        Tokens tokens = http.RequestServices.GetRequiredService<Tokens>();
        InnovationHubContext contexto = http.RequestServices.GetRequiredService<InnovationHubContext>();

        // 1. Firma y vencimiento: un token alterado, vencido o que no es un JWT da null
        DatosToken? datosToken = await tokens.VerificarAsync(partes[1]);
        if (datosToken == null)
        {
            return null;
        }

        // 2. Sesión cerrada: la firma sigue siendo válida, pero su jti está en la lista de revocados
        bool revocado = await contexto.RevokedTokens.AnyAsync(t => t.Jti == datosToken.Jti);
        if (revocado)
        {
            return null;
        }

        // 3. El usuario del token (sub) tiene que seguir existiendo
        Usuario? usuario = await contexto.Users.FirstOrDefaultAsync(u => u.Id == datosToken.IdUsuario);
        if (usuario == null)
        {
            return null;
        }

        return new SesionLeida(usuario, datosToken);
    }

    // Para las rutas que exigen sesión (columna "Sesión" del contrato)
    public static async Task RequerirAsync(HttpContext http)
    {
        SesionLeida? sesion = await LeerAsync(http);
        if (sesion == null)
        {
            throw new ErrorApi(401, "UNAUTHENTICATED", "Debes iniciar sesión para continuar.");
        }

        // Una cuenta inactiva no puede operar
        if (sesion.Usuario.Status != "active")
        {
            throw new ErrorApi(403, "ACCOUNT_INACTIVE", "La cuenta está inactiva.");
        }

        http.Items["usuario"] = sesion.Usuario;
        http.Items["token"] = sesion.Token;     // jti y vencimiento: los usa el cierre de sesión
    }

    // Para las rutas que funcionan con o sin sesión (columna "Opcional"): si no hay una sesión válida,
    // la petición sigue como visitante (sin usuario)
    public static async Task LeerOpcionalAsync(HttpContext http)
    {
        SesionLeida? sesion = await LeerAsync(http);
        if (sesion != null && sesion.Usuario.Status == "active")
        {
            http.Items["usuario"] = sesion.Usuario;
        }
    }

    // El usuario de la sesión (en Express era req.usuario). En una ruta opcional puede ser null
    public static Usuario? UsuarioOpcional(HttpContext http)
    {
        return http.Items["usuario"] as Usuario;
    }

    // El usuario de la sesión en las rutas con [RequerirSesion]: ahí siempre existe
    public static Usuario UsuarioActual(HttpContext http)
    {
        return (Usuario)http.Items["usuario"]!;
    }

    // Los datos del token de la sesión (en Express era req.token)
    public static DatosToken TokenActual(HttpContext http)
    {
        return (DatosToken)http.Items["token"]!;
    }
}

// [RequerirSesion]: la ruta exige un token válido de una cuenta activa
public class RequerirSesionAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate siguiente)
    {
        await Sesion.RequerirAsync(contexto.HttpContext);
        await siguiente();      // como next() en Express: sigue con el método del controlador
    }
}

// [SesionOpcional]: la ruta funciona con o sin sesión
public class SesionOpcionalAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate siguiente)
    {
        await Sesion.LeerOpcionalAsync(contexto.HttpContext);
        await siguiente();
    }
}

// [RequerirAdministrador]: primero exige sesión (como requerirSesion) y después que sea administrador
public class RequerirAdministradorAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate siguiente)
    {
        await Sesion.RequerirAsync(contexto.HttpContext);
        if (Sesion.UsuarioActual(contexto.HttpContext).Role != "admin")
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo un administrador puede realizar esta operación.");
        }
        await siguiente();
    }
}
