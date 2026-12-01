// Utilidades/ErrorApi.cs
// Error con la información que necesita la respuesta HTTP
// Lleva el código de estado (Status), el código estable del contrato (Codigo) y, en los errores de validación, la lista de campos inválidos (Detalles). Los servicios lo lanzan con throw y el middleware ManejoDeErrores lo convierte en la respuesta JSON uniforme (sección 1.6 del contrato).
public class ErrorApi : Exception
{
    public int Status { get; }
    public string Codigo { get; }
    public List<DetalleError> Detalles { get; }

    public ErrorApi(int status, string codigo, string mensaje, List<DetalleError>? detalles = null)
        : base(mensaje)
    {
        Status = status;
        Codigo = codigo;
        Detalles = detalles ?? new List<DetalleError>();
    }

    // Atajos para los dos errores que más se repiten
    public static ErrorApi DeValidacion(List<DetalleError> detalles)
    {
        return new ErrorApi(400, "VALIDATION_ERROR", "Los datos enviados no son válidos.", detalles);
    }

    public static ErrorApi NoEncontrado(string mensaje)
    {
        return new ErrorApi(404, "NOT_FOUND", mensaje);
    }
}
