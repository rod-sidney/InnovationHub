// Utilidades/CuerpoJson.cs
// Lee el cuerpo JSON de las peticiones y los parámetros de la consulta
// Hace el trabajo de express.json({ limit: '1mb' }) en Express: el controlador recibe el cuerpo tal como llegó (un JsonElement) y las validaciones revisan campo por campo, con los mismos mensajes que el servidor de Express
// Si ASP.NET Core convirtiera el cuerpo solo, los errores de un JSON mal escrito no tendrían la forma del contrato
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Primitives;

public static class CuerpoJson
{
    // Tamaño máximo del cuerpo: 1 MB (1024 x 1024 bytes)
    private const int LimiteBytes = 1024 * 1024;

    // El cuerpo que dejó el middleware LectorDeJson en la petición (como req.body en Express)
    public static JsonElement Del(HttpContext http)
    {
        return (JsonElement)http.Items["cuerpo"]!;
    }

    public static async Task<JsonElement> LeerAsync(HttpRequest peticion)
    {
        // 1. Solo se lee si la petición avisa que trae JSON (encabezado Content-Type)
        if (!EsJson(peticion.ContentType))
        {
            return ObjetoVacio();
        }

        // 2. Leer los bytes del cuerpo por partes, sin pasar del límite
        using MemoryStream bytes = new MemoryStream();
        byte[] bloque = new byte[16 * 1024];
        int leidos = await peticion.Body.ReadAsync(bloque, 0, bloque.Length);
        while (leidos > 0)
        {
            if (bytes.Length + leidos > LimiteBytes)
            {
                throw new ErrorApi(400, "PAYLOAD_TOO_LARGE", "La petición supera el tamaño máximo de 1 MB.");
            }
            bytes.Write(bloque, 0, leidos);
            leidos = await peticion.Body.ReadAsync(bloque, 0, bloque.Length);
        }

        // 3. Sin contenido: un objeto vacío (como req.body || {} en Express)
        if (bytes.Length == 0)
        {
            return ObjetoVacio();
        }

        // 4. Los bytes a texto UTF-8. Un byte que no es UTF-8 válido se cambia por el carácter �, como
        // hace Express, en lugar de terminar en un error 500. TrimStart quita la marca BOM si la trae
        string texto = Encoding.UTF8.GetString(bytes.ToArray()).TrimStart('﻿');

        // 5. Convertir el texto en JSON. Como express.json, solo acepta un objeto { } o una lista [ ]
        try
        {
            using JsonDocument documento = JsonDocument.Parse(texto);
            JsonElement raiz = documento.RootElement.Clone();   // Clone: sigue sirviendo después del using
            if (raiz.ValueKind == JsonValueKind.Object || raiz.ValueKind == JsonValueKind.Array)
            {
                return raiz;
            }
        }
        catch (JsonException)
        {
            // el texto no es JSON: se responde con el error de abajo
        }
        throw new ErrorApi(400, "INVALID_JSON", "El cuerpo de la petición no es JSON válido.");
    }

    // Los parámetros de la consulta (?page=2&sort=title) como un objeto JSON de textos, para que
    // las validaciones los revisen con las mismas reglas que el cuerpo. Si un parámetro se repite
    // (?q=a&q=b), su valor es una lista, igual que en Express.
    public static JsonElement DesdeConsulta(IQueryCollection consulta)
    {
        Dictionary<string, object> valores = new Dictionary<string, object>();
        foreach (KeyValuePair<string, StringValues> parametro in consulta)
        {
            if (parametro.Value.Count == 1)
            {
                valores[parametro.Key] = parametro.Value[0] ?? "";
            }
            else
            {
                valores[parametro.Key] = parametro.Value.ToArray();
            }
        }
        return JsonSerializer.SerializeToElement(valores);
    }

    // Un campo del cuerpo o de la consulta. null si no vino (como undefined en JavaScript)
    public static JsonElement? Campo(JsonElement cuerpo, string nombre)
    {
        if (cuerpo.ValueKind == JsonValueKind.Object && cuerpo.TryGetProperty(nombre, out JsonElement valor))
        {
            return valor;
        }
        return null;
    }

    // "application/json" o "application/json; charset=utf-8"
    private static bool EsJson(string? tipo)
    {
        if (tipo == null)
        {
            return false;
        }
        string sinParametros = tipo.Split(';')[0].Trim();
        return sinParametros.Equals("application/json", StringComparison.OrdinalIgnoreCase);
    }

    private static JsonElement ObjetoVacio()
    {
        return JsonSerializer.SerializeToElement(new Dictionary<string, object>());
    }
}
