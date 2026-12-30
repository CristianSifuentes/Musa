-- Sales context (D3): the relational PROJECTION of orders (D7). The Orders event store rules; these tables derive from
-- the events. Names in English (spec point 3): Pedidos → Orders, DetallePedidos → OrderLines. SQLDeep's columns plus the
-- approved changes:
--   D8   OrderId is an integer assigned by Sales, keeping 1–200 from the history. Not IDENTITY: the id travels in the
--        event and the projection copies it (rebuilding from the events gives the same ids). New ids come from the
--        sequences, which start after the history. Same for OrderLineId.
--   D14  Status uses Musa's states, in English, Cancelled included. Reportes keeps Musa's text (Pedidos.Estado).
--   D15  Counter and online: BranchId and EmployeeId both or neither. Delivery address (Musa's DeliveryDetails:
--        Street, City, Country) in three columns at the end: all three or none, and required online.
--   D3   No FKs to other contexts (CustomerId, BranchId, EmployeeId, ProductId); validated with local copies (D4).
--   D16  A NEW order's total comes from its lines: Sales enforces it when creating the order (a rule across rows does not
--        fit a CHECK). The history keeps its original total.
-- No data in step 2 (D18): the 200 orders arrive as events (D9).
-- Idempotent and NON-destructive: creates only what is missing; never drops.
USE musa_sales;
GO
IF OBJECT_ID(N'dbo.OrderId_Sequence', N'SO') IS NULL
    CREATE SEQUENCE dbo.OrderId_Sequence     AS INT START WITH 201 INCREMENT BY 1 NO CYCLE;
IF OBJECT_ID(N'dbo.OrderLineId_Sequence', N'SO') IS NULL
    CREATE SEQUENCE dbo.OrderLineId_Sequence AS INT START WITH 598 INCREMENT BY 1 NO CYCLE;
GO
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
CREATE TABLE dbo.Orders (                                            -- Pedidos
    OrderId         INT           NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,      -- PedidoID
    CustomerId      INT           NOT NULL,     -- ClienteID · Customers: no FK
    BranchId        INT           NULL,         -- SucursalID · Organization: no FK; NULL for an online order
    EmployeeId      INT           NULL,         -- EmpleadoID · Organization: no FK; NULL for an online order
    OrderDate       DATETIME2(0)  NOT NULL,     -- FechaPedido
    Status          NVARCHAR(20)  NOT NULL CONSTRAINT CK_Orders_Status       -- Estado
                        CHECK (Status IN (N'Created', N'Paid', N'Dispatched', N'Completed', N'Cancelled', N'Failed')),
    Total           DECIMAL(12,2) NOT NULL CONSTRAINT CK_Orders_Total CHECK (Total >= 0),
    Notes           NVARCHAR(MAX) NULL,         -- Notas
    DeliveryStreet  NVARCHAR(200) NULL,
    DeliveryCity    NVARCHAR(60)  NULL,
    DeliveryCountry NVARCHAR(60)  NULL,
    CONSTRAINT CK_Orders_BranchAndEmployee
        CHECK ((BranchId IS NULL AND EmployeeId IS NULL) OR (BranchId IS NOT NULL AND EmployeeId IS NOT NULL)),
    CONSTRAINT CK_Orders_DeliveryComplete
        CHECK ((DeliveryStreet IS NULL AND DeliveryCity IS NULL AND DeliveryCountry IS NULL)
            OR (DeliveryStreet IS NOT NULL AND DeliveryCity IS NOT NULL AND DeliveryCountry IS NOT NULL)),
    CONSTRAINT CK_Orders_OnlineHasDelivery
        CHECK (BranchId IS NOT NULL OR DeliveryStreet IS NOT NULL)
);
GO
IF OBJECT_ID(N'dbo.OrderLines', N'U') IS NULL
CREATE TABLE dbo.OrderLines (                                        -- DetallePedidos
    OrderLineId INT           NOT NULL CONSTRAINT PK_OrderLines PRIMARY KEY,      -- DetalleID
    OrderId     INT           NOT NULL CONSTRAINT FK_OrderLines_Orders REFERENCES dbo.Orders(OrderId),
    ProductId   INT           NOT NULL,         -- ProductoID · Catalog: no FK
    Quantity    INT           NOT NULL CONSTRAINT CK_OrderLines_Quantity  CHECK (Quantity > 0),   -- Cantidad
    UnitPrice   DECIMAL(10,2) NOT NULL CONSTRAINT CK_OrderLines_UnitPrice CHECK (UnitPrice >= 0), -- PrecioUnitario: price snapshot
    CONSTRAINT UQ_OrderLines_Order_Product UNIQUE (OrderId, ProductId)
);
GO
-- Spec, sección 5 (29/12/2026): despachar exige el número de guía del envío. NULL en la base porque el historial no lo
-- tiene; Sales lo exige al despachar un pedido nuevo. Se agrega aparte para que una base ya creada también lo reciba.
IF COL_LENGTH(N'dbo.Orders', N'TrackingNumber') IS NULL
    ALTER TABLE dbo.Orders ADD TrackingNumber NVARCHAR(50) NULL;
GO
-- Copias locales (D4, paso 6.1): lo que Sales necesita de otros contextos para aceptar un pedido sin preguntarles en
-- cada pedido. Las alimentan los eventos de musa.customers, musa.organization y musa.catalog; arrancan con una foto
-- de cada dueño (contextos/copias.sql). Solo los campos que Sales usa: nada de teléfonos ni direcciones.
IF OBJECT_ID(N'dbo.CustomersCopy', N'U') IS NULL
CREATE TABLE dbo.CustomersCopy (
    CustomerId INT NOT NULL CONSTRAINT PK_CustomersCopy PRIMARY KEY,
    FirstName NVARCHAR(60) NOT NULL, LastName NVARCHAR(60) NOT NULL, Email NVARCHAR(120) NOT NULL, IsActive BIT NOT NULL
);
IF OBJECT_ID(N'dbo.BranchesCopy', N'U') IS NULL
CREATE TABLE dbo.BranchesCopy (
    BranchId INT NOT NULL CONSTRAINT PK_BranchesCopy PRIMARY KEY, Name NVARCHAR(100) NOT NULL, IsActive BIT NOT NULL
);
IF OBJECT_ID(N'dbo.EmployeesCopy', N'U') IS NULL
CREATE TABLE dbo.EmployeesCopy (
    EmployeeId INT NOT NULL CONSTRAINT PK_EmployeesCopy PRIMARY KEY, BranchId INT NOT NULL,
    FirstName NVARCHAR(60) NOT NULL, LastName NVARCHAR(60) NOT NULL, IsActive BIT NOT NULL
);
IF OBJECT_ID(N'dbo.ProductsCopy', N'U') IS NULL
CREATE TABLE dbo.ProductsCopy (
    ProductId INT NOT NULL CONSTRAINT PK_ProductsCopy PRIMARY KEY, ProductCode VARCHAR(20) NOT NULL,
    Name NVARCHAR(120) NOT NULL, Price DECIMAL(10,2) NOT NULL, IsActive BIT NOT NULL
);
GO
-- Inbox del contexto (D6, paso 6.1): los mensajes ya aplicados, por consumer. Una reentrega no repite el efecto.
IF OBJECT_ID(N'dbo.Inbox', N'U') IS NULL
CREATE TABLE dbo.Inbox (
    Consumer          NVARCHAR(200) NOT NULL,
    MessageIdentifier NVARCHAR(100) NOT NULL,
    ProcessedUtc      DATETIME2(3)  NOT NULL,
    CONSTRAINT PK_Inbox PRIMARY KEY (Consumer, MessageIdentifier)
);
GO
-- Claves de idempotencia (paso 6.2, estación 6 §5): la misma Idempotency-Key durante 24 h devuelve el mismo pedido.
-- Se anota ANTES de reservar, con el OrderId ya asignado; si el pedido no llega a crearse, se borra.
IF OBJECT_ID(N'dbo.IdempotencyKeys', N'U') IS NULL
CREATE TABLE dbo.IdempotencyKeys (
    IdempotencyKey NVARCHAR(100) NOT NULL CONSTRAINT PK_IdempotencyKeys PRIMARY KEY,
    OrderId        INT           NOT NULL,
    CreatedUtc     DATETIME2(3)  NOT NULL
);
GO
-- D30 (Musa Web): the paged order list reads newest first; OrderId breaks ties within the same second.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_OrderDate' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE INDEX IX_Orders_OrderDate ON dbo.Orders (OrderDate DESC, OrderId DESC);
GO
