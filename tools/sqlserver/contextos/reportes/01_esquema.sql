-- Reportes: las 9 tablas de Musa juntas, SOLO LECTURA para los servicios (el permiso llega en el paso 2.7). Es una
-- proyección: hoy se siembra con los CSV de SQLDeep; después la alimentarán los eventos de cada contexto (D4).
-- Diseño (paso 2.6):
--   - Mismas columnas, tipos e IDENTITY que SQLDeep: los 89 ejercicios de lectura tienen que comportarse igual (el 89,
--     por ejemplo, inserta un pedido sin PedidoID). Quien proyecte escribe con SET IDENTITY_INSERT ON.
--   - PK SIN nombre, como en SQLDeep: el ejercicio 80 lista los índices de Pedidos (el arnés normaliza el sufijo
--     aleatorio, pero no un nombre distinto).
--   - Sin FK, UNIQUE ni CHECK: con consistencia eventual un pedido puede llegar antes que la copia de su cliente, y las
--     reglas ya las aplica el contexto dueño de cada tabla. Solo PK y valores por defecto.
--   - D15: Pedidos admite SucursalID y EmpleadoID NULL (pedido en línea) y suma la dirección de envío al final.
-- Idempotente y NO destructivo: crea solo lo que falta; nunca borra.
USE musa_reportes;
GO
IF OBJECT_ID(N'dbo.Paises', N'U') IS NULL
CREATE TABLE dbo.Paises (
    PaisID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    CodigoPais CHAR(2) NOT NULL, NombrePais NVARCHAR(60) NOT NULL, Continente NVARCHAR(40) NOT NULL);
IF OBJECT_ID(N'dbo.Categorias', N'U') IS NULL
CREATE TABLE dbo.Categorias (
    CategoriaID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NombreCategoria NVARCHAR(60) NOT NULL, Descripcion NVARCHAR(255) NULL);
IF OBJECT_ID(N'dbo.TiposCliente', N'U') IS NULL
CREATE TABLE dbo.TiposCliente (
    TipoClienteID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NombreTipo NVARCHAR(30) NOT NULL, Descripcion NVARCHAR(255) NULL);
IF OBJECT_ID(N'dbo.Sucursales', N'U') IS NULL
CREATE TABLE dbo.Sucursales (
    SucursalID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NombreSucursal NVARCHAR(100) NOT NULL, Ciudad NVARCHAR(60) NOT NULL, PaisID INT NOT NULL,
    DireccionCompleta NVARCHAR(200) NOT NULL, Activo BIT NOT NULL CONSTRAINT DF_Sucursales_Activo DEFAULT 1);
IF OBJECT_ID(N'dbo.Empleados', N'U') IS NULL
CREATE TABLE dbo.Empleados (
    EmpleadoID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Nombre NVARCHAR(60) NOT NULL, Apellido NVARCHAR(60) NOT NULL, Email NVARCHAR(120) NOT NULL, SucursalID INT NOT NULL,
    FechaIngreso DATE NOT NULL, Cargo NVARCHAR(60) NOT NULL, Activo BIT NOT NULL CONSTRAINT DF_Empleados_Activo DEFAULT 1);
IF OBJECT_ID(N'dbo.Clientes', N'U') IS NULL
CREATE TABLE dbo.Clientes (
    ClienteID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Nombre NVARCHAR(60) NOT NULL, Apellido NVARCHAR(60) NOT NULL, Email NVARCHAR(120) NOT NULL, Telefono VARCHAR(20) NULL,
    PaisID INT NOT NULL, Ciudad NVARCHAR(60) NOT NULL, TipoClienteID INT NOT NULL, FechaRegistro DATE NOT NULL,
    Activo BIT NOT NULL CONSTRAINT DF_Clientes_Activo DEFAULT 1);
IF OBJECT_ID(N'dbo.Productos', N'U') IS NULL
CREATE TABLE dbo.Productos (
    ProductoID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    CodigoProducto VARCHAR(20) NOT NULL, NombreProducto NVARCHAR(120) NOT NULL, CategoriaID INT NOT NULL,
    Precio DECIMAL(10,2) NOT NULL, Stock INT NOT NULL, Descripcion NVARCHAR(MAX) NULL,
    Activo BIT NOT NULL CONSTRAINT DF_Productos_Activo DEFAULT 1);
IF OBJECT_ID(N'dbo.Pedidos', N'U') IS NULL
CREATE TABLE dbo.Pedidos (
    PedidoID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ClienteID INT NOT NULL, SucursalID INT NULL, EmpleadoID INT NULL, FechaPedido DATETIME2(0) NOT NULL,
    Estado NVARCHAR(20) NOT NULL, Total DECIMAL(12,2) NOT NULL, Notas NVARCHAR(MAX) NULL,
    EnvioCalle NVARCHAR(200) NULL, EnvioCiudad NVARCHAR(60) NULL, EnvioPais NVARCHAR(60) NULL);   -- D15
IF OBJECT_ID(N'dbo.DetallePedidos', N'U') IS NULL
CREATE TABLE dbo.DetallePedidos (
    DetalleID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    PedidoID INT NOT NULL, ProductoID INT NOT NULL, Cantidad INT NOT NULL, PrecioUnitario DECIMAL(10,2) NOT NULL);
GO
