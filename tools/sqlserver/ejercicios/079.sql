-- Ejercicio 79 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DECLARE @Estado NVARCHAR(20) = N'Enviado',
        @SucursalID INT = NULL,
        @Desde DATE = '2024-10-01';
DECLARE @sql NVARCHAR(MAX) =
    N'SELECT PedidoID, ClienteID, SucursalID, FechaPedido, Estado, Total
      FROM dbo.Pedidos WHERE 1 = 1';
IF @Estado     IS NOT NULL SET @sql += N' AND Estado = @Estado';
IF @SucursalID IS NOT NULL SET @sql += N' AND SucursalID = @SucursalID';
IF @Desde      IS NOT NULL SET @sql += N' AND FechaPedido >= @Desde';
SET @sql += N' ORDER BY FechaPedido;';
PRINT @sql;
EXEC sys.sp_executesql @sql,
     N'@Estado NVARCHAR(20), @SucursalID INT, @Desde DATE',
     @Estado, @SucursalID, @Desde;
