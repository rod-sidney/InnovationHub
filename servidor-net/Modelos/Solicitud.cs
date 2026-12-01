// Modelos/Solicitud.cs
// La tabla Requests: las solicitudes de participación
// Es el modelo de servidor/src/modelos/Solicitud.js
public class Solicitud
{
    public int Id { get; set; }
    public int InitiativeId { get; set; }
    public int RequesterId { get; set; }
    public int SkillId { get; set; }
    public string Role { get; set; } = "";
    public string Availability { get; set; } = "";
    public string? Message { get; set; }
    public string Status { get; set; } = "pending";
    public string? ResponseComment { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navegaciones: la iniciativa, quien solicita y la competencia que aporta
    public Iniciativa Initiative { get; set; } = null!;
    public Usuario Requester { get; set; } = null!;
    public Competencia Skill { get; set; } = null!;
}
