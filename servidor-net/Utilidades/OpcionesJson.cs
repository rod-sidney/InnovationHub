// Utilidades/OpcionesJson.cs
// Cómo se convierte a JSON todo lo que responde la API
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

public static class OpcionesJson
{
    // JsonSerializerDefaults.Web: nombres en camelCase, como el contrato.
    // UnicodeRanges.All: escribe "sesión" tal cual y no "sesión".
    public static readonly JsonSerializerOptions Web = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    // Aplica las mismas opciones a las respuestas de los controladores
    public static void Aplicar(JsonSerializerOptions opciones)
    {
        opciones.Encoder = Web.Encoder;
    }
}
