// Utilidades/Configuracion.cs
// Lee la configuración de la API al arrancar
// Los valores salen de appsettings.json (lo que no es secreto). 
// Si falta uno obligatorio, la API no arranca y el mensaje dice cuál falta (igual que config/env.js en Express).
public class Configuracion
{
    public string OrigenCliente { get; set; } = "";
    public string CadenaConexion { get; set; } = "";
    public string ClaveJwt { get; set; } = "";
    public int HorasSesion { get; set; }

    public static Configuracion Leer(IConfiguration configuracion)
    {
        return new Configuracion
        {
            OrigenCliente = LeerObligatorio(configuracion, "OrigenCliente", "en appsettings.json"),
            CadenaConexion = LeerObligatorio(configuracion, "ConnectionStrings:InnovationHub",
                "en User Secrets. Ejecute el comando dotnet user-secrets set del README"),
            ClaveJwt = LeerClaveJwt(configuracion),
            HorasSesion = LeerHorasSesion(configuracion)
        };
    }

    // Clave secreta con la que la API firma los JWT. Quien la conozca puede fabricar tokens válidos:
    // por eso vive en User Secrets y se exige que sea larga (HS256 necesita al menos 32 bytes)
    private static string LeerClaveJwt(IConfiguration configuracion)
    {
        string clave = LeerObligatorio(configuracion, "Jwt:Clave",
            "en User Secrets. Ejecute el comando dotnet user-secrets set del README");
        if (clave.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Clave debe tener al menos 32 caracteres. Genere una con el comando del README.");
        }
        return clave;
    }

    // Horas que dura una sesión (HorasSesion en appsettings.json). Si falta o no es válida: 8
    private static int LeerHorasSesion(IConfiguration configuracion)
    {
        if (int.TryParse(configuracion["HorasSesion"], out int horas) && horas > 0)
        {
            return horas;
        }
        return 8;
    }

    // Devuelve el valor o detiene el arranque con un mensaje claro
    private static string LeerObligatorio(IConfiguration configuracion, string clave, string dondeVa)
    {
        string? valor = configuracion[clave];
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new InvalidOperationException($"Falta el valor '{clave}' {dondeVa}.");
        }
        return valor;
    }
}