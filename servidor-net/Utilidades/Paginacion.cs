// Utilidades/Paginacion.cs
// Lee page, size y sort de los listados y arma el sobre de la respuesta paginada
// Es paginacion.js del servidor de Express
// La paginación ocurre en SQL Server con Skip y Take: la API no descarga la tabla completa.
using System.Text.Json;

public class Paginacion
{
    public int Page { get; set; }
    public int Size { get; set; }
    public string Sort { get; set; } = "";

    // Cuántas filas saltar para llegar a la página pedida: la página 3 de 10 salta 20
    public int Salto => (Page - 1) * Size;

    // ordenesPermitidos: los valores aceptados en sort; el primero es el valor por defecto
    public static Paginacion Leer(List<DetalleError> errores, JsonElement consulta, string[] ordenesPermitidos)
    {
        int? page = Reglas.Entero(errores, "page", CuerpoJson.Campo(consulta, "page"),
            "el número de página (page)", 1, 100000, obligatorio: false);

        int? size = Reglas.Entero(errores, "size", CuerpoJson.Campo(consulta, "size"),
            "el tamaño de página (size)", 1, 50, obligatorio: false);

        string? sort = Reglas.Opcion(errores, "sort", CuerpoJson.Campo(consulta, "sort"),
            "el orden (sort)", ordenesPermitidos, obligatorio: false);

        // ?? : si no vino (null), se usa el valor por defecto
        return new Paginacion
        {
            Page = page ?? 1,
            Size = size ?? 10,
            Sort = sort ?? ordenesPermitidos[0]
        };
    }

    // El sobre que devuelven todos los listados paginados
    public PaginaDto<T> Armar<T>(List<T> datos, int total)
    {
        int totalPages = (int)Math.Ceiling(total / (double)Size);
        return new PaginaDto<T>(datos, Page, Size, total, totalPages);
    }
}
