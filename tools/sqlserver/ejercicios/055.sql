-- Ejercicio 55 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT NombreCategoria,
       ISNULL([2023], 0) AS [2023],
       ISNULL([2024], 0) AS [2024]
FROM (
    SELECT c.NombreCategoria, YEAR(pe.FechaPedido) AS Anio,
           d.Cantidad * d.PrecioUnitario AS Importe
    FROM DetallePedidos d
    JOIN Pedidos    pe ON pe.PedidoID   = d.PedidoID
    JOIN Productos  pr ON pr.ProductoID = d.ProductoID
    JOIN Categorias c  ON c.CategoriaID = pr.CategoriaID
    WHERE pe.Estado <> 'Cancelado'
) src
PIVOT (SUM(Importe) FOR Anio IN ([2023], [2024])) pv
ORDER BY NombreCategoria;
