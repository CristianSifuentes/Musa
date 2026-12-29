-- Contexto Organización (D3): Paises, Sucursales y Empleados, con las reglas de SQLDeep (01_crear_tablas.sql).
-- Las FK quedan DENTRO del contexto (Sucursales → Paises, Empleados → Sucursales). Clientes.PaisID, que apunta aquí desde
-- otro contexto, ya no es una FK: Clientes guardará una copia local de los países (D4).
-- Idempotente y NO destructivo: crea solo lo que falta; nunca borra. Las restricciones llevan nombre para poder
-- cambiarlas después con una migración.
USE musa_organizacion;
GO
IF OBJECT_ID(N'dbo.Paises', N'U') IS NULL
CREATE TABLE dbo.Paises (
    PaisID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Paises PRIMARY KEY,
    CodigoPais  CHAR(2)       NOT NULL CONSTRAINT UQ_Paises_CodigoPais UNIQUE,
    NombrePais  NVARCHAR(60)  NOT NULL,
    Continente  NVARCHAR(40)  NOT NULL
);
GO
IF OBJECT_ID(N'dbo.Sucursales', N'U') IS NULL
CREATE TABLE dbo.Sucursales (
    SucursalID        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sucursales PRIMARY KEY,
    NombreSucursal    NVARCHAR(100) NOT NULL,
    Ciudad            NVARCHAR(60)  NOT NULL,
    PaisID            INT           NOT NULL CONSTRAINT FK_Sucursales_Paises REFERENCES dbo.Paises(PaisID),
    DireccionCompleta NVARCHAR(200) NOT NULL,
    Activo            BIT           NOT NULL CONSTRAINT DF_Sucursales_Activo DEFAULT 1
);
GO
IF OBJECT_ID(N'dbo.Empleados', N'U') IS NULL
CREATE TABLE dbo.Empleados (
    EmpleadoID   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Empleados PRIMARY KEY,
    Nombre       NVARCHAR(60)  NOT NULL,
    Apellido     NVARCHAR(60)  NOT NULL,
    Email        NVARCHAR(120) NOT NULL CONSTRAINT UQ_Empleados_Email UNIQUE,
    SucursalID   INT           NOT NULL CONSTRAINT FK_Empleados_Sucursales REFERENCES dbo.Sucursales(SucursalID),
    FechaIngreso DATE          NOT NULL,
    Cargo        NVARCHAR(60)  NOT NULL,
    Activo       BIT           NOT NULL CONSTRAINT DF_Empleados_Activo DEFAULT 1
);
GO
