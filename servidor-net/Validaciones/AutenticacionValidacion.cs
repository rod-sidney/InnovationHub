// Validaciones/AutenticacionValidacion.cs
// Validación del registro y del inicio de sesión
// Es autenticacion.validacion.js del servidor de Express:
// el servidor repite las reglas que el cliente ya revisó, con los mismos mensajes
using System.Text.Json;
using System.Text.RegularExpressions;

public static class AutenticacionValidacion
{
    private static readonly Regex PatronNombre = new Regex("^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ' -]+$");
    private static readonly Regex PatronCorreo = new Regex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$");
    private static readonly Regex TieneLetra = new Regex("[A-Za-z]");
    private static readonly Regex TieneNumero = new Regex("[0-9]");
    private const string SoloLetras = "solo puede tener letras, espacios, apóstrofos o guiones.";

    // Nombre y apellidos. Es pública porque el perfil usa las mismas reglas
    public static NombresDto ValidarNombres(List<DetalleError> errores, JsonElement cuerpo)
    {
        string firstName = Reglas.Texto(errores, "firstName", CuerpoJson.Campo(cuerpo, "firstName"), "el nombre",
            obligatorio: true, minimo: 2, maximo: 40, patron: PatronNombre, mensajePatron: $"El nombre {SoloLetras}");

        string lastName = Reglas.Texto(errores, "lastName", CuerpoJson.Campo(cuerpo, "lastName"), "el primer apellido",
            obligatorio: true, minimo: 2, maximo: 40, patron: PatronNombre,
            mensajePatron: $"El primer apellido {SoloLetras}");

        string secondLastName = Reglas.Texto(errores, "secondLastName", CuerpoJson.Campo(cuerpo, "secondLastName"),
            "el segundo apellido", minimo: 2, maximo: 40, patron: PatronNombre,
            mensajePatron: $"El segundo apellido {SoloLetras}");

        return new NombresDto(firstName, lastName, secondLastName);
    }

    public static string ValidarCarrera(List<DetalleError> errores, JsonElement? valor)
    {
        return Reglas.Texto(errores, "career", valor, "la carrera o área", obligatorio: true, minimo: 3, maximo: 80);
    }

    private static string ValidarCorreo(List<DetalleError> errores, JsonElement? valor)
    {
        string correo = Reglas.Texto(errores, "email", valor, "el correo", obligatorio: true, maximo: 100,
            patron: PatronCorreo, mensajePatron: "El correo no tiene un formato válido.");
        return correo.ToLowerInvariant();
    }

    // POST /api/auth/register
    public static RegistroDto ValidarRegistro(JsonElement cuerpo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        NombresDto nombres = ValidarNombres(errores, cuerpo);
        string email = ValidarCorreo(errores, CuerpoJson.Campo(cuerpo, "email"));

        // A la contraseña no se le recortan espacios
        JsonElement? valorPassword = CuerpoJson.Campo(cuerpo, "password");
        string password = ComoTexto(valorPassword);
        if (password == "")
        {
            errores.Add(new DetalleError("password", "Falta la contraseña."));
        }
        else if (password.Length < 8 || password.Length > 64 || !TieneLetra.IsMatch(password)
            || !TieneNumero.IsMatch(password))
        {
            errores.Add(new DetalleError("password", "La contraseña debe tener de 8 a 64 caracteres, con letras y números."));
        }

        // Relación entre campos: la confirmación debe ser igual a la contraseña
        if (!MismoValor(CuerpoJson.Campo(cuerpo, "passwordConfirmation"), valorPassword))
        {
            errores.Add(new DetalleError("passwordConfirmation", "La confirmación no coincide con la contraseña."));
        }

        string? memberType = Reglas.Opcion(errores, "memberType", CuerpoJson.Campo(cuerpo, "memberType"),
            "el tipo de miembro", Valores.TiposMiembro);
        string career = ValidarCarrera(errores, CuerpoJson.Campo(cuerpo, "career"));

        // acceptTerms tiene que ser exactamente true
        JsonElement? acepta = CuerpoJson.Campo(cuerpo, "acceptTerms");
        if (acepta == null || acepta.Value.ValueKind != JsonValueKind.True)
        {
            errores.Add(new DetalleError("acceptTerms", "Debes aceptar los términos de uso."));
        }

        string? photo = Reglas.Imagen(errores, "photo", CuerpoJson.Campo(cuerpo, "photo"), "la foto", 300000);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new RegistroDto(nombres, email, password, memberType!, career, photo);
    }

    // POST /api/auth/login
    public static InicioSesionDto ValidarInicioSesion(JsonElement cuerpo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string email = ValidarCorreo(errores, CuerpoJson.Campo(cuerpo, "email"));

        string password = ComoTexto(CuerpoJson.Campo(cuerpo, "password"));
        if (password == "")
        {
            errores.Add(new DetalleError("password", "Falta la contraseña."));
        }

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new InicioSesionDto(email, password);
    }

    // El texto tal como vino, o "" si no es texto
    private static string ComoTexto(JsonElement? valor)
    {
        if (valor != null && valor.Value.ValueKind == JsonValueKind.String)
        {
            return valor.Value.GetString()!;
        }
        return "";
    }

    // ¿Vinieron los dos con el mismo valor? (como !== en JavaScript: los dos ausentes cuentan como iguales)
    private static bool MismoValor(JsonElement? a, JsonElement? b)
    {
        if (a == null || b == null)
        {
            return a == null && b == null;
        }
        if (a.Value.ValueKind != b.Value.ValueKind)
        {
            return false;
        }
        if (a.Value.ValueKind == JsonValueKind.String)
        {
            return a.Value.GetString() == b.Value.GetString();
        }
        if (a.Value.ValueKind == JsonValueKind.Number)
        {
            return a.Value.GetDouble() == b.Value.GetDouble();
        }
        // true, false o null: basta con que sean del mismo tipo. Dos objetos o dos listas nunca son
        // el mismo valor en JavaScript
        return a.Value.ValueKind != JsonValueKind.Object && a.Value.ValueKind != JsonValueKind.Array;
    }
}
