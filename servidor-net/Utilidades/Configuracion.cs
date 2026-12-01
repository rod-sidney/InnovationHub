// Utilidades/Configuracion.cs
// Lee la configuración de la API al arrancar
// Los valores salen de appsettings.json (lo que no es secreto). 
// Si falta uno obligatorio, la API no arranca y el mensaje dice cuál falta (igual que config/env.js en Express).
public class Configuracion
{
    public string OrigenCliente { get; set; } = "";
    public string CadenaConexion { get; set; } = "";

    public static Configuracion Leer(IConfiguration configuracion)
    {
        return new Configuracion
        {
            OrigenCliente = LeerObligatorio(configuracion, "OrigenCliente", "en appsettings.json"),
            CadenaConexion = LeerObligatorio(configuracion, "ConnectionStrings:InnovationHub",
                "en User Secrets. Ejecute el comando dotnet user-secrets set del README")
        };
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
