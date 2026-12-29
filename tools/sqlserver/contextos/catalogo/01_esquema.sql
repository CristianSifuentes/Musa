-- Contexto Catálogo (D3): Categorias y Productos, con las reglas de SQLDeep (01_crear_tablas.sql): código único,
-- precio ≥ 0 y stock ≥ 0. La FK interna se queda (Productos → Categorias).
-- Convive con Products de Scattered (MySQL + vista en Mongo), que no se toca: el paso de Catálogo migrará sus rutas
-- (expandir → migrar → contraer). Idempotente y NO destructivo: crea solo lo que falta; nunca borra.
USE musa_catalogo;
GO
IF OBJECT_ID(N'dbo.Categorias', N'U') IS NULL
CREATE TABLE dbo.Categorias (
    CategoriaID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categorias PRIMARY KEY,
    NombreCategoria NVARCHAR(60)  NOT NULL,
    Descripcion     NVARCHAR(255) NULL
);
GO
IF OBJECT_ID(N'dbo.Productos', N'U') IS NULL
CREATE TABLE dbo.Productos (
    ProductoID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Productos PRIMARY KEY,
    CodigoProducto VARCHAR(20)    NOT NULL CONSTRAINT UQ_Productos_CodigoProducto UNIQUE,
    NombreProducto NVARCHAR(120)  NOT NULL,
    CategoriaID    INT            NOT NULL CONSTRAINT FK_Productos_Categorias REFERENCES dbo.Categorias(CategoriaID),
    Precio         DECIMAL(10,2)  NOT NULL CONSTRAINT CK_Productos_Precio CHECK (Precio >= 0),   -- precio de HOY
    Stock          INT            NOT NULL CONSTRAINT CK_Productos_Stock  CHECK (Stock >= 0),
    Descripcion    NVARCHAR(MAX)  NULL,
    Activo         BIT            NOT NULL CONSTRAINT DF_Productos_Activo DEFAULT 1
);
GO
