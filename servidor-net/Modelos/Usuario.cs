// Modelos/Usuario.cs
// La tabla Users y sus dos tablas hijas: UserSkills y UserInterests
// modelo de servidor/src/modelos/Usuario.js
// en MongoDB las competencias y los intereses vivían dentro del documento del usuario
// en SQL Server cada lista es una tabla aparte
// Cada propiedad se llama igual que su columna
using Microsoft.EntityFrameworkCore;

public class Usuario
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? SecondLastName { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";     // hash de bcrypt: ninguna respuesta lo incluye
    public string MemberType { get; set; } = "";
    public string Role { get; set; } = "user";
    public string Career { get; set; } = "";
    public string? Description { get; set; }
    public string? Availability { get; set; }
    public string? Portfolio { get; set; }
    public string? Photo { get; set; }
    public string Status { get; set; } = "active";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navegaciones de lista: las filas de UserSkills y de UserInterests de este usuario
    public List<CompetenciaDeUsuario> Skills { get; set; } = new List<CompetenciaDeUsuario>();
    public List<InteresDeUsuario> Interests { get; set; } = new List<InteresDeUsuario>();
}

// Una fila de UserSkills: qué competencia tiene el usuario y con qué nivel.
// El nivel es un dato de la relación, por eso esta tabla intermedia sí tiene clase.
// [PrimaryKey]: la llave es la pareja UserId + SkillId (llave compuesta, igual que en el script)
[PrimaryKey(nameof(UserId), nameof(SkillId))]
public class CompetenciaDeUsuario
{
    public int UserId { get; set; }
    public int SkillId { get; set; }
    public string Level { get; set; } = "";

    // Navegaciones: con User + UserId y Skill + SkillId, EF reconoce las dos llaves foráneas
    public Usuario User { get; set; } = null!;
    public Competencia Skill { get; set; } = null!;
}

// Una fila de UserInterests: un interés del usuario (una fila por cada texto de la lista)
[PrimaryKey(nameof(UserId), nameof(Interest))]
public class InteresDeUsuario
{
    public int UserId { get; set; }
    public string Interest { get; set; } = "";

    public Usuario User { get; set; } = null!;
}
