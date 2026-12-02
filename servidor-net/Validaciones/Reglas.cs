// Validaciones/Reglas.cs
// Funciones para validar los datos que llegan en las peticiones
// Es reglas.js del servidor de Express, con los mismos mensajes
// Cada función revisa un campo: si no cumple, agrega un DetalleError { field, message } a la lista "errores" y devuelve un valor neutro
// Al final, la validación de cada ruta responde una sola vez con 400 y todos los campos inválidos. Si el valor es válido, la función lo devuelve limpio (por ejemplo, sin espacios).
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

public static class Reglas
{
    // Los identificadores son números enteros positivos escritos como texto: "7"
    // (en Express eran ObjectId de MongoDB de 24 caracteres)
    private static readonly Regex PatronId = new Regex("^[1-9][0-9]*$");
    private static readonly Regex PatronFecha = new Regex("^[0-9]{4}-[0-9]{2}-[0-9]{2}$");
    private static readonly Regex PatronImagen = new Regex("^data:image/(jpeg|png|webp|gif);base64,[A-Za-z0-9+/=]+$");
    private static readonly Regex PatronEnlaceHttps = new Regex(@"^https://\S+$");

    // "el título" -> "El título"
    private static string Capitalizar(string texto)
    {
        return char.ToUpper(texto[0]) + texto.Substring(1);
    }

    // Vacío: no vino, vino null o vino "" (estaVacio en reglas.js)
    public static bool EstaVacio(JsonElement? valor)
    {
        return valor == null
            || valor.Value.ValueKind == JsonValueKind.Null
            || (valor.Value.ValueKind == JsonValueKind.String && valor.Value.GetString() == "");
    }

    // El texto de un JsonElement, o null si no es texto
    private static string? ComoTexto(JsonElement? valor)
    {
        if (valor != null && valor.Value.ValueKind == JsonValueKind.String)
        {
            return valor.Value.GetString();
        }
        return null;
    }

    // ¿El texto tiene la forma de un identificador y cabe en un int?
    public static bool EsIdValido(string? valor)
    {
        return valor != null && PatronId.IsMatch(valor) && int.TryParse(valor, out _);
    }

    // El número de un identificador de la URL; null si no es válido (el servicio responde 404)
    public static int? LeerId(string? valor)
    {
        if (!EsIdValido(valor))
        {
            return null;
        }
        return int.Parse(valor!);
    }

    // Los campos opcionales vacíos se guardan como NULL en la base (y no como "")
    public static string? VacioANulo(string texto)
    {
        if (texto == "")
        {
            return null;
        }
        return texto;
    }

    // ¿Son el mismo texto para SQL Server? La base compara sin distinguir mayúsculas ni tildes
    // (Modern_Spanish_CI_AI): "Móvil" y "movil" son la misma etiqueta
    public static bool MismoTexto(string a, string b)
    {
        return string.Compare(a, b, CultureInfo.InvariantCulture,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;
    }

    // ¿El texto contiene lo buscado? Con la misma regla que SQL Server: sin distinguir mayúsculas ni
    // tildes. Sirve para filtrar listas que ya están en memoria (como el equipo)
    public static bool ContieneTexto(string texto, string buscado)
    {
        return CultureInfo.InvariantCulture.CompareInfo.IndexOf(texto, buscado,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }

    // Texto con largo mínimo y máximo (0 = sin máximo) y un patrón si se indica
    public static string Texto(List<DetalleError> errores, string campo, JsonElement? valor, string nombre,
        bool obligatorio = false, int minimo = 0, int maximo = 0, Regex? patron = null, string mensajePatron = "")
    {
        if (EstaVacio(valor))
        {
            if (obligatorio) errores.Add(new DetalleError(campo, $"Falta {nombre}."));
            return "";
        }

        string? texto = ComoTexto(valor);
        if (texto == null)
        {
            errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)} debe ser texto."));
            return "";
        }

        string limpio = texto.Trim();

        if (limpio == "")
        {
            if (obligatorio) errores.Add(new DetalleError(campo, $"Falta {nombre}."));
            return "";
        }

        if (limpio.Length < minimo)
        {
            errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)} debe tener al menos {minimo} caracteres."));
        }
        else if (maximo > 0 && limpio.Length > maximo)
        {
            errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)} admite como máximo {maximo} caracteres."));
        }
        else if (patron != null && !patron.IsMatch(limpio))
        {
            errores.Add(new DetalleError(campo, mensajePatron));
        }

        return limpio;
    }

    // Uno de los valores permitidos (las listas de Utilidades/Valores.cs)
    public static string? Opcion(List<DetalleError> errores, string campo, JsonElement? valor, string nombre,
        string[] permitidos, bool obligatorio = true)
    {
        if (EstaVacio(valor))
        {
            if (obligatorio) errores.Add(new DetalleError(campo, $"Falta {nombre}."));
            return null;
        }

        string? texto = ComoTexto(valor);
        if (texto == null || !permitidos.Contains(texto))
        {
            errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)} no tiene un valor permitido."));
            return null;
        }

        return texto;
    }

    // Número entero dentro de un rango. Acepta "5" porque la consulta de la URL siempre llega como texto
    public static int? Entero(List<DetalleError> errores, string campo, JsonElement? valor, string nombre,
        int minimo, int maximo, bool obligatorio = true)
    {
        if (EstaVacio(valor))
        {
            if (obligatorio) errores.Add(new DetalleError(campo, $"Falta {nombre}."));
            return null;
        }

        double numero = double.NaN;
        if (valor!.Value.ValueKind == JsonValueKind.Number)
        {
            numero = valor.Value.GetDouble();
        }
        else if (valor.Value.ValueKind == JsonValueKind.String)
        {
            if (!double.TryParse(valor.Value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out numero))
            {
                numero = double.NaN;
            }
        }

        bool esEntero = !double.IsNaN(numero) && !double.IsInfinity(numero) && numero == Math.Floor(numero);
        if (!esEntero || numero < minimo || numero > maximo)
        {
            errores.Add(new DetalleError(campo,
                $"{Capitalizar(nombre)} debe ser un número entero entre {minimo} y {maximo}."));
            return null;
        }

        return (int)numero;
    }

    // Identificador de una fila (por ejemplo, la competencia en un filtro)
    public static int? Id(List<DetalleError> errores, string campo, JsonElement? valor, string nombre,
        bool obligatorio = true)
    {
        if (EstaVacio(valor))
        {
            if (obligatorio) errores.Add(new DetalleError(campo, $"Falta {nombre}."));
            return null;
        }

        string? texto = ComoTexto(valor);
        if (!EsIdValido(texto))
        {
            errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)} no es un identificador válido."));
            return null;
        }

        return int.Parse(texto!);
    }

    // Lista de textos cortos sin repetidos, como las etiquetas
    public static List<string> ListaDeTextos(List<DetalleError> errores, string campo, JsonElement? valor,
        string nombre, int maximo, int largoMaximo, int minimo = 0)
    {
        List<string> limpios = new List<string>();

        if (!EstaVacio(valor))
        {
            if (valor!.Value.ValueKind != JsonValueKind.Array)
            {
                errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)}: se esperaba una lista."));
                return new List<string>();
            }

            foreach (JsonElement elemento in valor.Value.EnumerateArray())
            {
                string? texto = ComoTexto(elemento);
                if (texto == null || texto.Trim() == "")
                {
                    errores.Add(new DetalleError(campo, $"Cada elemento de {nombre} debe ser un texto no vacío."));
                    return new List<string>();
                }

                string limpio = texto.Trim();

                if (limpio.Length > largoMaximo)
                {
                    errores.Add(new DetalleError(campo,
                        $"Cada elemento de {nombre} admite como máximo {largoMaximo} caracteres."));
                    return new List<string>();
                }

                if (limpios.Any(otro => MismoTexto(otro, limpio)))
                {
                    errores.Add(new DetalleError(campo, $"Hay elementos repetidos en {nombre}: \"{limpio}\"."));
                    return new List<string>();
                }

                limpios.Add(limpio);
            }
        }

        if (limpios.Count < minimo)
        {
            errores.Add(new DetalleError(campo, $"Se necesita al menos {minimo} elemento en {nombre}."));
        }
        else if (limpios.Count > maximo)
        {
            errores.Add(new DetalleError(campo, $"Se permiten como máximo {maximo} elementos en {nombre}."));
        }

        return limpios;
    }

    // Lista de identificadores sin repetidos, como las competencias requeridas
    public static List<int> ListaDeIds(List<DetalleError> errores, string campo, JsonElement? valor,
        string nombre, int maximo, int minimo = 0)
    {
        List<string> textos = new List<string>();

        if (!EstaVacio(valor))
        {
            if (valor!.Value.ValueKind != JsonValueKind.Array)
            {
                errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)}: se esperaba una lista."));
                return new List<int>();
            }

            foreach (JsonElement elemento in valor.Value.EnumerateArray())
            {
                string? texto = ComoTexto(elemento);
                if (!EsIdValido(texto))
                {
                    errores.Add(new DetalleError(campo, $"Hay identificadores inválidos en {nombre}."));
                    return new List<int>();
                }
                textos.Add(texto!);
            }

            if (textos.Distinct().Count() != textos.Count)
            {
                errores.Add(new DetalleError(campo, $"Hay elementos repetidos en {nombre}."));
                return new List<int>();
            }
        }

        if (textos.Count < minimo)
        {
            errores.Add(new DetalleError(campo, $"Se necesita al menos {minimo} elemento en {nombre}."));
        }
        else if (textos.Count > maximo)
        {
            errores.Add(new DetalleError(campo, $"Se permiten como máximo {maximo} elementos en {nombre}."));
        }

        return textos.Select(texto => int.Parse(texto)).ToList();
    }

    // Fecha sin hora con el formato AAAA-MM-DD
    public static DateOnly? Fecha(List<DetalleError> errores, string campo, JsonElement? valor, string nombre,
        bool obligatorio = true)
    {
        if (EstaVacio(valor))
        {
            if (obligatorio) errores.Add(new DetalleError(campo, $"Falta {nombre}."));
            return null;
        }

        string? texto = ComoTexto(valor);
        if (texto == null || !PatronFecha.IsMatch(texto))
        {
            errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)} debe tener el formato AAAA-MM-DD."));
            return null;
        }

        // TryParseExact falla si la fecha no existe (por ejemplo, 2026-02-30)
        if (!DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
            out DateOnly resultado))
        {
            errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)} no es una fecha válida."));
            return null;
        }

        return resultado;
    }

    // Imagen opcional: null, un enlace https:// o una imagen en formato data URL
    public static string? Imagen(List<DetalleError> errores, string campo, JsonElement? valor, string nombre,
        int maximoCaracteres)
    {
        if (EstaVacio(valor))
        {
            return null;
        }

        string? texto = ComoTexto(valor);

        if (texto != null && PatronEnlaceHttps.IsMatch(texto) && texto.Length <= 500)
        {
            return texto;
        }

        if (texto != null && PatronImagen.IsMatch(texto))
        {
            if (texto.Length <= maximoCaracteres) return texto;

            errores.Add(new DetalleError(campo, $"{Capitalizar(nombre)} es demasiado grande."));
            return null;
        }

        errores.Add(new DetalleError(campo,
            $"{Capitalizar(nombre)} debe ser una imagen JPG, PNG, WEBP o GIF, o un enlace https://."));
        return null;
    }
}
