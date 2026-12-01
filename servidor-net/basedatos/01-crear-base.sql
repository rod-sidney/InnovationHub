-- 01-crear-base.sql
-- Crea la base de datos InnovationHub con sus tablas, llaves, restricciones e índices.
-- Es el diseño de docs/modelo-datos.md (sección 2, «Tablas»): Database First, como en los
-- laboratorios de Entity Framework. La base la crea este script y EF Core solo la usa.
--
-- Cómo ejecutarlo: en VS Code, con la extensión SQL Server (mssql), conectarse a localhost\SQLEXPRESS
-- y ejecutar todo el archivo. Después se ejecuta 02-datos-prueba.sql.
-- Si la base ya existe, la borra y la crea de nuevo (se pierden los datos).

-- Opciones que exigen los índices filtrados (secciones 3 y 4). VS Code y SQL Server Management
-- Studio ya las traen encendidas, pero sqlcmd no: se escriben aquí para que funcione en cualquiera
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

USE master;
GO

-- Si la API está encendida, tiene conexiones abiertas y SQL Server no deja borrar la base:
-- SINGLE_USER WITH ROLLBACK IMMEDIATE cierra esas conexiones antes de borrarla
IF DB_ID('InnovationHub') IS NOT NULL
BEGIN
    ALTER DATABASE InnovationHub SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE InnovationHub;
END
GO

-- Modern_Spanish_CI_AI: las comparaciones no distinguen mayúsculas (CI) ni tildes (AI), y el orden
-- alfabético es el del español. Por eso "ANA@..." y "ana@..." son el mismo correo, y buscar "lucia"
-- encuentra a "Lucía".
CREATE DATABASE InnovationHub COLLATE Modern_Spanish_CI_AI;
GO

USE InnovationHub;
GO


-- ── 1. Tablas que no apuntan a ninguna otra ──────────────────────────────────

-- Usuarios. La cuenta no se borra: se desactiva (Status = 'inactive')
CREATE TABLE Users (
    Id              INT IDENTITY(1, 1) NOT NULL,
    FirstName       NVARCHAR(40)   NOT NULL,
    LastName        NVARCHAR(40)   NOT NULL,
    SecondLastName  NVARCHAR(40)   NULL,
    Email           NVARCHAR(100)  NOT NULL,
    PasswordHash    NVARCHAR(60)   NOT NULL,   -- hash de bcrypt; ninguna respuesta lo incluye
    MemberType      NVARCHAR(10)   NOT NULL,
    Role            NVARCHAR(10)   NOT NULL CONSTRAINT DF_Users_Role DEFAULT 'user',
    Career          NVARCHAR(80)   NOT NULL,
    Description     NVARCHAR(500)  NULL,
    Availability    NVARCHAR(10)   NULL,
    Portfolio       NVARCHAR(200)  NULL,
    Photo           NVARCHAR(MAX)  NULL,       -- enlace o imagen en data URL
    Status          NVARCHAR(10)   NOT NULL CONSTRAINT DF_Users_Status DEFAULT 'active',
    CreatedAt       DATETIME2      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2      NOT NULL CONSTRAINT DF_Users_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Users PRIMARY KEY (Id),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),                                    -- RN-01
    CONSTRAINT CK_Users_MemberType CHECK (MemberType IN ('student', 'teacher', 'staff')),
    CONSTRAINT CK_Users_Role CHECK (Role IN ('user', 'admin')),
    CONSTRAINT CK_Users_Availability CHECK (Availability IN ('low', 'medium', 'high')),
    CONSTRAINT CK_Users_Status CHECK (Status IN ('active', 'inactive'))
);
GO

-- Catálogo de competencias
CREATE TABLE Skills (
    Id        INT IDENTITY(1, 1) NOT NULL,
    Name      NVARCHAR(60) NOT NULL,
    Category  NVARCHAR(60) NOT NULL,
    CONSTRAINT PK_Skills PRIMARY KEY (Id),
    CONSTRAINT UQ_Skills_Name UNIQUE (Name)
);
GO


-- ── 2. Tablas que apuntan a Users o a Skills ─────────────────────────────────

-- Competencias de cada usuario (muchos a muchos con un dato propio: el nivel)
CREATE TABLE UserSkills (
    UserId   INT          NOT NULL,
    SkillId  INT          NOT NULL,
    Level    NVARCHAR(15) NOT NULL,
    CONSTRAINT PK_UserSkills PRIMARY KEY (UserId, SkillId),
    CONSTRAINT FK_UserSkills_Users FOREIGN KEY (UserId) REFERENCES Users (Id) ON DELETE CASCADE,
    CONSTRAINT FK_UserSkills_Skills FOREIGN KEY (SkillId) REFERENCES Skills (Id),
    CONSTRAINT CK_UserSkills_Level CHECK (Level IN ('basic', 'intermediate', 'advanced'))
);
GO

-- Intereses de cada usuario (lista de textos: una fila por interés)
CREATE TABLE UserInterests (
    UserId    INT          NOT NULL,
    Interest  NVARCHAR(40) NOT NULL,
    CONSTRAINT PK_UserInterests PRIMARY KEY (UserId, Interest),
    CONSTRAINT FK_UserInterests_Users FOREIGN KEY (UserId) REFERENCES Users (Id) ON DELETE CASCADE
);
GO

-- Iniciativas. OwnerId es obligatorio: exactamente un propietario (RN-02)
CREATE TABLE Initiatives (
    Id             INT IDENTITY(1, 1) NOT NULL,
    Title          NVARCHAR(100)  NOT NULL,
    Type           NVARCHAR(10)   NOT NULL,
    Category       NVARCHAR(20)   NOT NULL,
    Summary        NVARCHAR(300)  NOT NULL,
    Description    NVARCHAR(3000) NOT NULL,
    Problem        NVARCHAR(1000) NULL,
    Beneficiaries  NVARCHAR(150)  NULL,
    Visibility     NVARCHAR(15)   NOT NULL,
    Status         NVARCHAR(15)   NOT NULL CONSTRAINT DF_Initiatives_Status DEFAULT 'published',
    OwnerId        INT            NOT NULL,
    MemberLimit    INT            NOT NULL,
    Image          NVARCHAR(MAX)  NULL,
    CreatedAt      DATETIME2      NOT NULL CONSTRAINT DF_Initiatives_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt      DATETIME2      NOT NULL CONSTRAINT DF_Initiatives_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Initiatives PRIMARY KEY (Id),
    CONSTRAINT FK_Initiatives_Users FOREIGN KEY (OwnerId) REFERENCES Users (Id),
    CONSTRAINT CK_Initiatives_Type CHECK (Type IN ('idea', 'need', 'challenge')),           -- RN-04
    CONSTRAINT CK_Initiatives_Category CHECK (Category IN ('technology', 'education', 'sustainability',
        'social_impact', 'business', 'health', 'culture', 'other')),
    CONSTRAINT CK_Initiatives_Visibility CHECK (Visibility IN ('public', 'institutional', 'restricted', 'private')),  -- RN-05
    CONSTRAINT CK_Initiatives_Status CHECK (Status IN ('draft', 'published', 'team_building', 'converted', 'archived')),
    CONSTRAINT CK_Initiatives_MemberLimit CHECK (MemberLimit BETWEEN 1 AND 20)
);
GO

-- Tokens de las sesiones cerradas: el servidor rechaza un JWT si su jti está aquí
CREATE TABLE RevokedTokens (
    Jti        UNIQUEIDENTIFIER NOT NULL,
    UserId     INT              NOT NULL,
    ExpiresAt  DATETIME2        NOT NULL,   -- fecha en que el token habría vencido
    CreatedAt  DATETIME2        NOT NULL CONSTRAINT DF_RevokedTokens_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_RevokedTokens PRIMARY KEY (Jti),
    CONSTRAINT FK_RevokedTokens_Users FOREIGN KEY (UserId) REFERENCES Users (Id) ON DELETE CASCADE
);
GO


-- ── 3. Tablas que apuntan a Initiatives ──────────────────────────────────────

-- Competencias que requiere cada iniciativa (muchos a muchos sin datos propios)
CREATE TABLE InitiativeSkills (
    InitiativeId  INT NOT NULL,
    SkillId       INT NOT NULL,
    CONSTRAINT PK_InitiativeSkills PRIMARY KEY (InitiativeId, SkillId),
    CONSTRAINT FK_InitiativeSkills_Initiatives FOREIGN KEY (InitiativeId) REFERENCES Initiatives (Id) ON DELETE CASCADE,
    CONSTRAINT FK_InitiativeSkills_Skills FOREIGN KEY (SkillId) REFERENCES Skills (Id)
);
GO

-- Etiquetas de cada iniciativa (lista de textos)
CREATE TABLE InitiativeTags (
    InitiativeId  INT          NOT NULL,
    Tag           NVARCHAR(30) NOT NULL,
    CONSTRAINT PK_InitiativeTags PRIMARY KEY (InitiativeId, Tag),
    CONSTRAINT FK_InitiativeTags_Initiatives FOREIGN KEY (InitiativeId) REFERENCES Initiatives (Id) ON DELETE CASCADE
);
GO

-- Equipo de cada iniciativa. RemovedAt vacío = sigue en el equipo; con fecha = se retiró.
-- La llave es un Id propio (y no la pareja InitiativeId + UserId) para que alguien pueda volver
-- al equipo después de retirarse
CREATE TABLE InitiativeMembers (
    Id             INT IDENTITY(1, 1) NOT NULL,
    InitiativeId   INT           NOT NULL,
    UserId         INT           NOT NULL,
    Role           NVARCHAR(60)  NOT NULL,
    JoinedAt       DATETIME2     NOT NULL,
    RemovedAt      DATETIME2     NULL,
    RemovalReason  NVARCHAR(300) NULL,
    CONSTRAINT PK_InitiativeMembers PRIMARY KEY (Id),
    CONSTRAINT FK_InitiativeMembers_Initiatives FOREIGN KEY (InitiativeId) REFERENCES Initiatives (Id) ON DELETE CASCADE,
    CONSTRAINT FK_InitiativeMembers_Users FOREIGN KEY (UserId) REFERENCES Users (Id),
    CONSTRAINT CK_InitiativeMembers_RemovedAt CHECK (RemovedAt IS NULL OR RemovedAt >= JoinedAt)
);
GO

-- Índice único filtrado: una persona no puede estar dos veces en el equipo actual (RN-15)
CREATE UNIQUE INDEX UX_InitiativeMembers_Actual
    ON InitiativeMembers (InitiativeId, UserId)
    WHERE RemovedAt IS NULL;
GO

-- Solicitudes de participación
CREATE TABLE Requests (
    Id               INT IDENTITY(1, 1) NOT NULL,
    InitiativeId     INT           NOT NULL,
    RequesterId      INT           NOT NULL,
    SkillId          INT           NOT NULL,
    Role             NVARCHAR(60)  NOT NULL,
    Availability     NVARCHAR(10)  NOT NULL,
    Message          NVARCHAR(500) NULL,
    Status           NVARCHAR(10)  NOT NULL CONSTRAINT DF_Requests_Status DEFAULT 'pending',
    ResponseComment  NVARCHAR(300) NULL,
    DecidedAt        DATETIME2     NULL,
    CreatedAt        DATETIME2     NOT NULL CONSTRAINT DF_Requests_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt        DATETIME2     NOT NULL CONSTRAINT DF_Requests_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Requests PRIMARY KEY (Id),
    -- Sin CASCADE: una iniciativa con solicitudes no se borra, se archiva (RN-09)
    CONSTRAINT FK_Requests_Initiatives FOREIGN KEY (InitiativeId) REFERENCES Initiatives (Id),
    CONSTRAINT FK_Requests_Users FOREIGN KEY (RequesterId) REFERENCES Users (Id),
    CONSTRAINT FK_Requests_Skills FOREIGN KEY (SkillId) REFERENCES Skills (Id),
    CONSTRAINT CK_Requests_Availability CHECK (Availability IN ('low', 'medium', 'high')),
    CONSTRAINT CK_Requests_Status CHECK (Status IN ('pending', 'accepted', 'rejected', 'cancelled'))
);
GO

-- Índice único filtrado: una sola solicitud pendiente por persona e iniciativa (RN-11)
CREATE UNIQUE INDEX UX_Requests_Pendiente
    ON Requests (InitiativeId, RequesterId)
    WHERE Status = 'pending';
GO

-- Proyectos. UNIQUE en InitiativeId: una iniciativa genera un solo proyecto (RN-18)
CREATE TABLE Projects (
    Id                INT IDENTITY(1, 1) NOT NULL,
    InitiativeId      INT            NOT NULL,
    OwnerId           INT            NOT NULL,
    Name              NVARCHAR(100)  NOT NULL,
    Objective         NVARCHAR(500)  NOT NULL,
    Description       NVARCHAR(2000) NOT NULL,
    StartDate         DATE           NOT NULL,
    EstimatedEndDate  DATE           NULL,
    Status            NVARCHAR(15)   NOT NULL CONSTRAINT DF_Projects_Status DEFAULT 'planning',
    RepositoryOwner   NVARCHAR(100)  NULL,
    RepositoryName    NVARCHAR(100)  NULL,
    CreatedAt         DATETIME2      NOT NULL CONSTRAINT DF_Projects_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt         DATETIME2      NOT NULL CONSTRAINT DF_Projects_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Projects PRIMARY KEY (Id),
    -- Sin CASCADE: la iniciativa convertida se conserva (RN-19)
    CONSTRAINT FK_Projects_Initiatives FOREIGN KEY (InitiativeId) REFERENCES Initiatives (Id),
    CONSTRAINT FK_Projects_Users FOREIGN KEY (OwnerId) REFERENCES Users (Id),
    CONSTRAINT UQ_Projects_InitiativeId UNIQUE (InitiativeId),
    CONSTRAINT CK_Projects_Dates CHECK (EstimatedEndDate IS NULL OR EstimatedEndDate >= StartDate),
    CONSTRAINT CK_Projects_Status CHECK (Status IN ('planning', 'in_progress', 'paused', 'finished', 'archived')),
    -- El repositorio lleva propietario y nombre juntos, o ninguno de los dos
    CONSTRAINT CK_Projects_Repository CHECK (
        (RepositoryOwner IS NULL AND RepositoryName IS NULL)
        OR (RepositoryOwner IS NOT NULL AND RepositoryName IS NOT NULL))
);
GO


-- ── 4. Tabla que apunta a Projects ───────────────────────────────────────────

-- Tecnologías de cada proyecto (lista de textos)
CREATE TABLE ProjectTechnologies (
    ProjectId   INT          NOT NULL,
    Technology  NVARCHAR(40) NOT NULL,
    CONSTRAINT PK_ProjectTechnologies PRIMARY KEY (ProjectId, Technology),
    CONSTRAINT FK_ProjectTechnologies_Projects FOREIGN KEY (ProjectId) REFERENCES Projects (Id) ON DELETE CASCADE
);
GO


-- ── 5. Índices para las búsquedas más frecuentes ─────────────────────────────
-- Las llaves primarias ya tienen índice; estos aceleran los filtros por llave foránea.

CREATE INDEX IX_Initiatives_OwnerId ON Initiatives (OwnerId);
CREATE INDEX IX_InitiativeMembers_UserId ON InitiativeMembers (UserId);
CREATE INDEX IX_Requests_RequesterId ON Requests (RequesterId, CreatedAt);
CREATE INDEX IX_Requests_InitiativeId ON Requests (InitiativeId, Status);
CREATE INDEX IX_Projects_OwnerId ON Projects (OwnerId);
GO

PRINT 'Base de datos InnovationHub creada. Ahora ejecute 02-datos-prueba.sql.';
GO
