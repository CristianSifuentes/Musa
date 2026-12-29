-- Ejercicio 90 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DECLARE @cols NVARCHAR(MAX), @sql NVARCHAR(MAX);
SELECT @cols = STRING_AGG(QUOTENAME(Periodo), ', ') WITHIN GROUP (ORDER BY Periodo)
FROM (SELECT DISTINCT CONCAT(YEAR(FechaPedido), '-T', DATEPART(QUARTER, FechaPedido)) AS Periodo
      FROM Pedidos WHERE Estado <> 'Cancelado') x;
SET @sql = N'
SELECT NombreCategoria, ' + @cols + N'
FROM (
    SELECT c.NombreCategoria,
           CONCAT(YEAR(pe.FechaPedido), ''-T'', DATEPART(QUARTER, pe.FechaPedido)) AS Periodo,
           d.Cantidad * d.PrecioUnitario AS Importe
    FROM DetallePedidos d
    JOIN Pedidos    pe ON pe.PedidoID   = d.PedidoID
    JOIN Productos  pr ON pr.ProductoID = d.ProductoID
    JOIN Categorias c  ON c.CategoriaID = pr.CategoriaID
    WHERE pe.Estado <> ''Cancelado''
) src
PIVOT (SUM(Importe) FOR Periodo IN (' + @cols + N')) pv
ORDER BY NombreCategoria;';
EXEC sys.sp_executesql @sql;
