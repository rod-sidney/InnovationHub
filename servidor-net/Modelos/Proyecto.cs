// Modelos/Proyecto.cs
// La tabla Projects y su tabla hija ProjectTechnologies
// modelo de servidor/src/modelos/Proyecto.js
// en MongoDB era un objeto { owner, name }, aquí son dos columnas: las dos con valor o las dos vacías.
using Microsoft.EntityFrameworkCore;

public class Proyecto
{
    public int Id { get; set; }
    public int InitiativeId { get; set; }
    public int OwnerId { get; set; }
    public string Name { get; set; } = "";
    public string Objective { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly StartDate { get; set; }              // DateOnly: columna DATE (fecha sin hora)
    public DateOnly? EstimatedEndDate { get; set; }
    public string Status { get; set; } = "planning";
    public string? RepositoryOwner { get; set; }
    public string? RepositoryName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navegaciones: la iniciativa de origen (de ahí sale el equipo) y el propietario
    public Iniciativa Initiative { get; set; } = null!;
    public Usuario Owner { get; set; } = null!;
    public List<TecnologiaDeProyecto> Technologies { get; set; } = new List<TecnologiaDeProyecto>();
}

// Una fila de ProjectTechnologies: una tecnología del proyecto
[PrimaryKey(nameof(ProjectId), nameof(Technology))]
public class TecnologiaDeProyecto
{
    public int ProjectId { get; set; }
    public string Technology { get; set; } = "";

    public Proyecto Project { get; set; } = null!;
}
