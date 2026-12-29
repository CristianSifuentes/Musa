-- Customers context (D3): CustomerTypes and Customers, with the SQLDeep rules (01_crear_tablas.sql).
-- Names in English (spec point 3); same column order and types as SQLDeep's TiposCliente and Clientes.
-- The internal FK stays (Customers → CustomerTypes). Customers.CountryId points to Organization, ANOTHER context: it is not
-- a FK (no FKs across databases). The local copy of countries that Customers will receive by events validates it (D4).
-- Idempotent and NON-destructive: creates only what is missing; never drops.
USE musa_customers;
GO
IF OBJECT_ID(N'dbo.CustomerTypes', N'U') IS NULL
CREATE TABLE dbo.CustomerTypes (                                     -- TiposCliente
    CustomerTypeId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomerTypes PRIMARY KEY, -- TipoClienteID
    Name           NVARCHAR(30)  NOT NULL,                           -- NombreTipo
    Description    NVARCHAR(255) NULL                                -- Descripcion
);
GO
IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
CREATE TABLE dbo.Customers (                                         -- Clientes
    CustomerId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,    -- ClienteID
    FirstName      NVARCHAR(60)  NOT NULL,                           -- Nombre
    LastName       NVARCHAR(60)  NOT NULL,                           -- Apellido
    Email          NVARCHAR(120) NOT NULL CONSTRAINT UQ_Customers_Email UNIQUE,
    Phone          VARCHAR(20)   NULL,                               -- Telefono
    CountryId      INT           NOT NULL,                           -- PaisID · Organization: no FK (D3); local copy (D4)
    City           NVARCHAR(60)  NOT NULL,                           -- Ciudad
    CustomerTypeId INT           NOT NULL CONSTRAINT FK_Customers_CustomerTypes REFERENCES dbo.CustomerTypes(CustomerTypeId),
    RegisteredOn   DATE          NOT NULL,                           -- FechaRegistro
    IsActive       BIT           NOT NULL CONSTRAINT DF_Customers_IsActive DEFAULT 1 -- Activo
);
GO
