-- Organization context (D3): Countries, Branches and Employees, with the SQLDeep rules (01_crear_tablas.sql).
-- Names in English (spec point 3, 29/12/2026); same column ORDER and TYPES as SQLDeep's Paises, Sucursales and Empleados,
-- so the CSVs load by position and datos.sh compares them with musa_referencia.
-- FKs stay INSIDE the context (Branches → Countries, Employees → Branches). Customers.CountryId, which points here from
-- another context, is not a FK: Customers keeps a local copy of the countries (D4).
-- Idempotent and NON-destructive: creates only what is missing; never drops. Constraints are named so a migration can
-- change them later.
USE musa_organization;
GO
IF OBJECT_ID(N'dbo.Countries', N'U') IS NULL
CREATE TABLE dbo.Countries (                                         -- Paises
    CountryId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Countries PRIMARY KEY,   -- PaisID
    CountryCode CHAR(2)       NOT NULL CONSTRAINT UQ_Countries_CountryCode UNIQUE, -- CodigoPais
    Name        NVARCHAR(60)  NOT NULL,                              -- NombrePais
    Continent   NVARCHAR(40)  NOT NULL                               -- Continente
);
GO
IF OBJECT_ID(N'dbo.Branches', N'U') IS NULL
CREATE TABLE dbo.Branches (                                          -- Sucursales
    BranchId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Branches PRIMARY KEY,     -- SucursalID
    Name        NVARCHAR(100) NOT NULL,                              -- NombreSucursal
    City        NVARCHAR(60)  NOT NULL,                              -- Ciudad
    CountryId   INT           NOT NULL CONSTRAINT FK_Branches_Countries REFERENCES dbo.Countries(CountryId), -- PaisID
    Address     NVARCHAR(200) NOT NULL,                              -- DireccionCompleta
    IsActive    BIT           NOT NULL CONSTRAINT DF_Branches_IsActive DEFAULT 1 -- Activo
);
GO
IF OBJECT_ID(N'dbo.Employees', N'U') IS NULL
CREATE TABLE dbo.Employees (                                         -- Empleados
    EmployeeId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Employees PRIMARY KEY,   -- EmpleadoID
    FirstName   NVARCHAR(60)  NOT NULL,                              -- Nombre
    LastName    NVARCHAR(60)  NOT NULL,                              -- Apellido
    Email       NVARCHAR(120) NOT NULL CONSTRAINT UQ_Employees_Email UNIQUE,
    BranchId    INT           NOT NULL CONSTRAINT FK_Employees_Branches REFERENCES dbo.Branches(BranchId), -- SucursalID
    HireDate    DATE          NOT NULL,                              -- FechaIngreso
    JobTitle    NVARCHAR(60)  NOT NULL,                              -- Cargo
    IsActive    BIT           NOT NULL CONSTRAINT DF_Employees_IsActive DEFAULT 1 -- Activo
);
GO
-- Outbox del contexto (paso 5, D6): el cambio y el evento que lo anuncia, en la misma transacción; el relevo lo publica en
-- musa.<context>. Misma forma que en musa_catalog.
IF OBJECT_ID(N'dbo.Outbox', N'U') IS NULL
CREATE TABLE dbo.Outbox (
    Id           NVARCHAR(64)  NOT NULL CONSTRAINT PK_Outbox PRIMARY KEY,
    MessageType  NVARCHAR(512) NOT NULL,
    Payload      NVARCHAR(MAX) NOT NULL,
    RoutingKey   NVARCHAR(100) NULL,
    CreatedUtc   DATETIME2(6)  NOT NULL,
    PublishedUtc DATETIME2(6)  NULL,
    Attempts     INT           NOT NULL CONSTRAINT DF_Outbox_Attempts DEFAULT 0,
    INDEX IX_Outbox_Pendientes (PublishedUtc, CreatedUtc)
);
GO
