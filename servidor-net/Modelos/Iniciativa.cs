// Modelos/Iniciativa.cs
// La tabla Initiatives y sus tablas hijas: InitiativeSkills, InitiativeTags e InitiativeMembers
// modelo de servidor/src/modelos/Iniciativa.js
// en SQL Server cada lista es una tabla aparte.
using Microsoft.EntityFrameworkCore;

public class Iniciativa
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string Category { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Problem { get; set; }
    public string? Beneficiaries { get; set; }
    public string Visibility { get; set; } = "";
    public string Status { get; set; } = "published";
    public int OwnerId { get; set; }
    public int MemberLimit { get; set; }
    public string? Image { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // El propietario. Con Owner + OwnerId, EF reconoce la llave foránea hacia Users
    public Usuario Owner { get; set; } = null!;

    // Navegaciones de lista: las filas de las tablas hijas de esta iniciativa
    public List<CompetenciaDeIniciativa> Skills { get; set; } = new List<CompetenciaDeIniciativa>();
    public List<EtiquetaDeIniciativa> Tags { get; set; } = new List<EtiquetaDeIniciativa>();
    // Todo el historial del equipo: los integrantes actuales (RemovedAt null) y los que se retiraron
    public List<MiembroDeIniciativa> Members { get; set; } = new List<MiembroDeIniciativa>();
}

// Una fila de InitiativeSkills: una competencia que requiere la iniciativa
[PrimaryKey(nameof(InitiativeId), nameof(SkillId))]
public class CompetenciaDeIniciativa
{
    public int InitiativeId { get; set; }
    public int SkillId { get; set; }

    public Iniciativa Initiative { get; set; } = null!;
    public Competencia Skill { get; set; } = null!;
}

// Una fila de InitiativeTags: una etiqueta de la iniciativa
[PrimaryKey(nameof(InitiativeId), nameof(Tag))]
public class EtiquetaDeIniciativa
{
    public int InitiativeId { get; set; }
    public string Tag { get; set; } = "";

    public Iniciativa Initiative { get; set; } = null!;
}

// Una fila de InitiativeMembers: alguien que está (o estuvo) en el equipo.
// RemovedAt null = sigue en el equipo; con fecha = se retiró (el historial no se borra)
public class MiembroDeIniciativa
{
    public int Id { get; set; }
    public int InitiativeId { get; set; }
    public int UserId { get; set; }
    public string Role { get; set; } = "";
    public DateTime JoinedAt { get; set; }
    public DateTime? RemovedAt { get; set; }
    public string? RemovalReason { get; set; }

    public Iniciativa Initiative { get; set; } = null!;
    public Usuario User { get; set; } = null!;
}
