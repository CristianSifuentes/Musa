-- Contexto Ventas (D3): la PROYECCIÓN relacional de los pedidos (D7). Manda el event store de Orders; estas tablas se
-- derivan de los eventos. Columnas de SQLDeep (01_crear_tablas.sql) más los ajustes aprobados:
--   D8   PedidoID entero que asigna Ventas, conservando 1–200 del historial. No es IDENTITY: el ID viaja en el evento y
--        la proyección lo copia (así se puede reconstruir desde los eventos y da los mismos IDs). Los nuevos salen de
--        las secuencias, que empiezan después de la historia. Lo mismo para DetalleID.
--   D14  Estado guarda el texto de Musa; incluye Pagado (de Scattered) y Cancelado.
--   D15  Mostrador y en línea: SucursalID y EmpleadoID, los dos o ninguno. Dirección de envío (DeliveryDetails de
--        Scattered: Street, City, Country) en tres columnas al final: las tres o ninguna, y obligatoria en línea.
--   D3   Sin FK hacia otros contextos (ClienteID, SucursalID, EmpleadoID, ProductoID); se validan con copias locales (D4).
--   D16  El total de un pedido NUEVO sale de sus líneas: lo garantiza Ventas al crear el pedido (una regla entre filas no
--        cabe en un CHECK). El historial conserva su total original.
-- Sin datos en el paso 2 (D18): los 200 pedidos llegan como eventos (D9).
-- Idempotente y NO destructivo: crea solo lo que falta; nunca borra.
USE musa_ventas;
GO
IF OBJECT_ID(N'dbo.PedidoID_Secuencia', N'SO') IS NULL
    CREATE SEQUENCE dbo.PedidoID_Secuencia AS INT START WITH 201 INCREMENT BY 1 NO CYCLE;
IF OBJECT_ID(N'dbo.DetalleID_Secuencia', N'SO') IS NULL
    CREATE SEQUENCE dbo.DetalleID_Secuencia AS INT START WITH 598 INCREMENT BY 1 NO CYCLE;
GO
IF OBJECT_ID(N'dbo.Pedidos', N'U') IS NULL
CREATE TABLE dbo.Pedidos (
    PedidoID    INT           NOT NULL CONSTRAINT PK_Pedidos PRIMARY KEY,
    ClienteID   INT           NOT NULL,   -- de Clientes: sin FK
    SucursalID  INT           NULL,       -- de Organización: sin FK; NULL en un pedido en línea
    EmpleadoID  INT           NULL,       -- de Organización: sin FK; NULL en un pedido en línea
    FechaPedido DATETIME2(0)  NOT NULL,
    Estado      NVARCHAR(20)  NOT NULL CONSTRAINT CK_Pedidos_Estado
                    CHECK (Estado IN (N'En proceso', N'Pagado', N'Enviado', N'Completado', N'Cancelado', N'Fallido')),
    Total       DECIMAL(12,2) NOT NULL CONSTRAINT CK_Pedidos_Total CHECK (Total >= 0),
    Notas       NVARCHAR(MAX) NULL,
    EnvioCalle  NVARCHAR(200) NULL,
    EnvioCiudad NVARCHAR(60)  NULL,
    EnvioPais   NVARCHAR(60)  NULL,
    CONSTRAINT CK_Pedidos_SucursalYEmpleado
        CHECK ((SucursalID IS NULL AND EmpleadoID IS NULL) OR (SucursalID IS NOT NULL AND EmpleadoID IS NOT NULL)),
    CONSTRAINT CK_Pedidos_DireccionCompleta
        CHECK ((EnvioCalle IS NULL AND EnvioCiudad IS NULL AND EnvioPais IS NULL)
            OR (EnvioCalle IS NOT NULL AND EnvioCiudad IS NOT NULL AND EnvioPais IS NOT NULL)),
    CONSTRAINT CK_Pedidos_EnLineaConDireccion
        CHECK (SucursalID IS NOT NULL OR EnvioCalle IS NOT NULL)
);
GO
IF OBJECT_ID(N'dbo.DetallePedidos', N'U') IS NULL
CREATE TABLE dbo.DetallePedidos (
    DetalleID      INT           NOT NULL CONSTRAINT PK_DetallePedidos PRIMARY KEY,
    PedidoID       INT           NOT NULL CONSTRAINT FK_DetallePedidos_Pedidos REFERENCES dbo.Pedidos(PedidoID),
    ProductoID     INT           NOT NULL,   -- de Catálogo: sin FK
    Cantidad       INT           NOT NULL CONSTRAINT CK_DetallePedidos_Cantidad CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(10,2) NOT NULL CONSTRAINT CK_DetallePedidos_Precio CHECK (PrecioUnitario >= 0),   -- foto del precio
    CONSTRAINT UQ_Detalle_Pedido_Producto UNIQUE (PedidoID, ProductoID)
);
GO
