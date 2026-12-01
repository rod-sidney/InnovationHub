// Utilidades/BaseDeDatos.cs
// Ayuda para reconocer los errores de SQL Server
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

public static class BaseDeDatos
{
    // ¿SQL Server rechazó el cambio porque repetía un valor que debe ser único? (en MongoDB era el
    // error 11000). Pasa si dos peticiones iguales llegan a la vez: las dos revisan antes de guardar,
    // las dos ven que no existe y la base detiene a la segunda.
    // 2627: restricción UNIQUE o llave primaria. 2601: índice único (como los índices filtrados)
    public static bool EsDuplicado(DbUpdateException error)
    {
        SqlException? sql = error.InnerException as SqlException;
        return sql != null && (sql.Number == 2627 || sql.Number == 2601);
    }
}
