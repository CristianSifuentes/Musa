-- Contexto Clientes (D3): TiposCliente y Clientes, con las reglas de SQLDeep (01_crear_tablas.sql).
-- La FK interna se queda (Clientes → TiposCliente). Clientes.PaisID apunta a Organización, OTRO contexto: deja de ser FK
-- (no hay FK entre bases). Lo validará la copia local de países que Clientes recibirá por eventos (D4).
-- Idempotente y NO destructivo: crea solo lo que falta; nunca borra.
USE musa_clientes;
GO
IF OBJECT_ID(N'dbo.TiposCliente', N'U') IS NULL
CREATE TABLE dbo.TiposCliente (
    TipoClienteID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TiposCliente PRIMARY KEY,
    NombreTipo    NVARCHAR(30)  NOT NULL,
    Descripcion   NVARCHAR(255) NULL
);
GO
IF OBJECT_ID(N'dbo.Clientes', N'U') IS NULL
CREATE TABLE dbo.Clientes (
    ClienteID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clientes PRIMARY KEY,
    Nombre        NVARCHAR(60)  NOT NULL,
    Apellido      NVARCHAR(60)  NOT NULL,
    Email         NVARCHAR(120) NOT NULL CONSTRAINT UQ_Clientes_Email UNIQUE,
    Telefono      VARCHAR(20)   NULL,
    PaisID        INT           NOT NULL,   -- de Organización: sin FK (D3); la valida la copia local (D4)
    Ciudad        NVARCHAR(60)  NOT NULL,
    TipoClienteID INT           NOT NULL CONSTRAINT FK_Clientes_TiposCliente REFERENCES dbo.TiposCliente(TipoClienteID),
    FechaRegistro DATE          NOT NULL,
    Activo        BIT           NOT NULL CONSTRAINT DF_Clientes_Activo DEFAULT 1
);
GO
