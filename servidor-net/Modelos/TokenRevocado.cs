// Modelos/TokenRevocado.cs
// La tabla RevokedTokens: los tokens de las sesiones cerradas
// modelo de servidor/src/modelos/TokenRevocado.js.
// Al cerrar sesión, el jti del token se guarda aquí y la API rechaza ese token aunque todavía no haya vencido.
using System.ComponentModel.DataAnnotations;

public class TokenRevocado
{
    // [Key]: la llave primaria es Jti. EF solo reconoce sola una llave que se llame Id
    [Key]
    public Guid Jti { get; set; }                  // Guid: columna UNIQUEIDENTIFIER
    public int UserId { get; set; }
    public DateTime ExpiresAt { get; set; }        // cuándo habría vencido el token
    public DateTime CreatedAt { get; set; }
}
