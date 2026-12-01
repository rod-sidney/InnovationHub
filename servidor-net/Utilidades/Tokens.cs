// Utilidades/Tokens.cs
// Tokens de sesión con JSON Web Token (JWT)
// Es tokens.js del servidor de Express.
// Un JWT tiene tres partes separadas por puntos: encabezado.datos.firma. 
// El encabezado y los datos van en Base64 (cualquiera los puede leer), por eso los datos solo llevan identificadores. La firma se calcula con la clave secreta de la API
// (Jwt:Clave en User Secrets): si alguien cambia los datos, la firma ya no coincide.
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

// Lo que interesa de un token válido: de quién es (sub), su identificador (jti) y cuándo vence (exp)
public record DatosToken(int IdUsuario, Guid Jti, DateTime Vence);

public class Tokens
{
    private Configuracion configuracion;
    private SymmetricSecurityKey clave;
    private JsonWebTokenHandler manejador = new JsonWebTokenHandler();

    public Tokens(Configuracion configuracion)
    {
        this.configuracion = configuracion;
        // HS256: firma con HMAC-SHA256 y una sola clave secreta que solo conoce la API
        clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuracion.ClaveJwt));
    }

    // Crea el token de una sesión nueva
    // sub (subject) = id del usuario; jti (JWT ID) = id único de este token, sirve para revocarlo
    // al cerrar sesión. Expires agrega exp: vence HorasSesion después de ahora (8 por defecto)
    public string Crear(int idUsuario)
    {
        DateTime ahora = DateTime.UtcNow;
        SecurityTokenDescriptor descripcion = new SecurityTokenDescriptor
        {
            Claims = new Dictionary<string, object>
            {
                ["sub"] = idUsuario.ToString(),
                ["jti"] = Guid.NewGuid().ToString()
            },
            IssuedAt = ahora,
            Expires = ahora.AddHours(configuracion.HorasSesion),
            SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256)
        };
        return manejador.CreateToken(descripcion);
    }

    // Comprueba la firma y el vencimiento. Devuelve los datos del token, o null si fue alterado,
    // ya venció o no es un JWT
    public async Task<DatosToken?> VerificarAsync(string token)
    {
        TokenValidationParameters reglas = new TokenValidationParameters
        {
            IssuerSigningKey = clave,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },   // no acepta otro algoritmo
            ValidateIssuer = false,        // la API no usa emisor (iss) ni audiencia (aud), igual que Express
            ValidateAudience = false,
            ValidateLifetime = true,       // revisa exp
            ClockSkew = TimeSpan.Zero      // sin minutos de tolerancia: vence a la hora exacta
        };

        TokenValidationResult resultado = await manejador.ValidateTokenAsync(token, reglas);
        if (!resultado.IsValid)
        {
            return null;
        }

        JsonWebToken jwt = (JsonWebToken)resultado.SecurityToken;
        if (!int.TryParse(jwt.Subject, out int idUsuario) || !Guid.TryParse(jwt.Id, out Guid jti))
        {
            return null;
        }
        return new DatosToken(idUsuario, jti, jwt.ValidTo);
    }
}
