-- Catalog context (D3): Categories and Products, with the SQLDeep rules (01_crear_tablas.sql): unique code, price >= 0
-- and stock >= 0. The internal FK stays (Products → Categories).
-- Names in English (spec point 3); same column order and types as SQLDeep's Categorias and Productos.
-- Lives alongside Musa's Products (MySQL + Mongo view), untouched: the Catalog step will move its routes over
-- (expand → migrate → contract). Idempotent and NON-destructive: creates only what is missing; never drops.
USE musa_catalog;
GO
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
CREATE TABLE dbo.Categories (                                        -- Categorias
    CategoryId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,  -- CategoriaID
    Name        NVARCHAR(60)  NOT NULL,                              -- NombreCategoria
    Description NVARCHAR(255) NULL                                   -- Descripcion
);
GO
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
CREATE TABLE dbo.Products (                                          -- Productos
    ProductId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,    -- ProductoID
    ProductCode VARCHAR(20)    NOT NULL CONSTRAINT UQ_Products_ProductCode UNIQUE, -- CodigoProducto
    Name        NVARCHAR(120)  NOT NULL,                             -- NombreProducto
    CategoryId  INT            NOT NULL CONSTRAINT FK_Products_Categories REFERENCES dbo.Categories(CategoryId),
    Price       DECIMAL(10,2)  NOT NULL CONSTRAINT CK_Products_Price CHECK (Price >= 0),  -- Precio: TODAY's price
    Stock       INT            NOT NULL CONSTRAINT CK_Products_Stock CHECK (Stock >= 0),
    Description NVARCHAR(MAX)  NULL,                                 -- Descripcion
    IsActive    BIT            NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT 1 -- Activo
);
GO
-- Outbox del contexto Catalog (paso 4.2, D6): cada cambio guarda aquí, en la misma transacción, el mensaje que lo anuncia;
-- el relevo lo publica en musa.catalog. Misma forma que OutboxMessage de Shared.Communication.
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
-- Reservas de stock (paso 4.3, D5): la llamada síncrona de la saga de Sales. Una reserva por pedido (OrderId, D8); se
-- confirma con OrderCreated (paso 6), se libera por la saga o vence a los 15 minutos. Status: Pending, Confirmed,
-- Released, Expired. Cada línea guarda el precio del día (la foto que usará el pedido).
IF OBJECT_ID(N'dbo.Reservations', N'U') IS NULL
CREATE TABLE dbo.Reservations (
    OrderId    INT          NOT NULL CONSTRAINT PK_Reservations PRIMARY KEY,
    Status     NVARCHAR(20) NOT NULL CONSTRAINT CK_Reservations_Status CHECK (Status IN (N'Pending', N'Confirmed', N'Released', N'Expired')),
    CreatedUtc DATETIME2(3) NOT NULL,
    ExpiresUtc DATETIME2(3) NOT NULL,
    INDEX IX_Reservations_Vencen (Status, ExpiresUtc)
);
GO
IF OBJECT_ID(N'dbo.ReservationLines', N'U') IS NULL
CREATE TABLE dbo.ReservationLines (
    OrderId   INT           NOT NULL CONSTRAINT FK_ReservationLines_Reservations REFERENCES dbo.Reservations(OrderId),
    ProductId INT           NOT NULL CONSTRAINT FK_ReservationLines_Products REFERENCES dbo.Products(ProductId),
    Quantity  INT           NOT NULL CONSTRAINT CK_ReservationLines_Quantity CHECK (Quantity > 0),
    UnitPrice DECIMAL(10,2) NOT NULL,
    CONSTRAINT PK_ReservationLines PRIMARY KEY (OrderId, ProductId)
);
GO
-- Inbox de Catalog (paso 6.4, D6): Catalog consume los eventos de Sales (confirmar y liberar reservas).
IF OBJECT_ID(N'dbo.Inbox', N'U') IS NULL
CREATE TABLE dbo.Inbox (
    Consumer          NVARCHAR(200) NOT NULL,
    MessageIdentifier NVARCHAR(100) NOT NULL,
    ProcessedUtc      DATETIME2(3)  NOT NULL,
    CONSTRAINT PK_Inbox PRIMARY KEY (Consumer, MessageIdentifier)
);
GO
-- D33: every accepted manual stock adjustment keeps its reason. Append-only. What orders move is in Reservations.
IF OBJECT_ID(N'dbo.StockAdjustments', N'U') IS NULL
CREATE TABLE dbo.StockAdjustments (
    StockAdjustmentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StockAdjustments PRIMARY KEY,
    ProductId         INT           NOT NULL CONSTRAINT FK_StockAdjustments_Products REFERENCES dbo.Products(ProductId),
    Delta             INT           NOT NULL CONSTRAINT CK_StockAdjustments_Delta CHECK (Delta <> 0),
    OldStock          INT           NOT NULL,
    NewStock          INT           NOT NULL,
    Reason            NVARCHAR(255) NOT NULL,
    CreatedUtc        DATETIME2(3)  NOT NULL,
    INDEX IX_StockAdjustments_Product (ProductId, StockAdjustmentId DESC)
);
GO
