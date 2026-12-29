-- Siembra de Reportes: los 9 CSV de SQLDeep (D17) con sus mismos IDs. Solo carga una tabla si está VACÍA: cuando la
-- alimenten los eventos, esto ya no toca nada.
USE musa_reportes;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Paises)         BULK INSERT dbo.Paises         FROM '/tmp/csv16/01_Paises.csv'         WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
IF NOT EXISTS (SELECT 1 FROM dbo.Categorias)     BULK INSERT dbo.Categorias     FROM '/tmp/csv16/02_Categorias.csv'     WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
IF NOT EXISTS (SELECT 1 FROM dbo.TiposCliente)   BULK INSERT dbo.TiposCliente   FROM '/tmp/csv16/03_TiposCliente.csv'   WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
IF NOT EXISTS (SELECT 1 FROM dbo.Sucursales)     BULK INSERT dbo.Sucursales     FROM '/tmp/csv16/04_Sucursales.csv'     WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
IF NOT EXISTS (SELECT 1 FROM dbo.Empleados)      BULK INSERT dbo.Empleados      FROM '/tmp/csv16/05_Empleados.csv'      WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
IF NOT EXISTS (SELECT 1 FROM dbo.Clientes)       BULK INSERT dbo.Clientes       FROM '/tmp/csv16/06_Clientes.csv'       WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos)      BULK INSERT dbo.Productos      FROM '/tmp/csv16/07_Productos.csv'      WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
IF NOT EXISTS (SELECT 1 FROM dbo.DetallePedidos) BULK INSERT dbo.DetallePedidos FROM '/tmp/csv16/09_DetallePedidos.csv' WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
GO
-- Pedidos tiene 3 columnas más que el CSV (D15): se carga por una tabla temporal con las 8 de SQLDeep.
IF NOT EXISTS (SELECT 1 FROM dbo.Pedidos)
BEGIN
    CREATE TABLE #Pedidos (PedidoID INT, ClienteID INT, SucursalID INT, EmpleadoID INT, FechaPedido DATETIME2(0),
                           Estado NVARCHAR(20), Total DECIMAL(12,2), Notas NVARCHAR(MAX));
    BULK INSERT #Pedidos FROM '/tmp/csv16/08_Pedidos.csv' WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', TABLOCK);
    SET IDENTITY_INSERT dbo.Pedidos ON;
    INSERT dbo.Pedidos (PedidoID, ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total, Notas)
        SELECT PedidoID, ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total, Notas FROM #Pedidos ORDER BY PedidoID;
    SET IDENTITY_INSERT dbo.Pedidos OFF;
END
GO
