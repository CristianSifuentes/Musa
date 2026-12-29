-- Ejercicio 58 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT YEAR(pe.FechaPedido) AS Anio,
       c.NombreCategoria,
       SUM(d.Cantidad * d.PrecioUnitario) AS Importe,
       CASE GROUPING_ID(YEAR(pe.FechaPedido), c.NombreCategoria)
            WHEN 1 THEN 'Por año' WHEN 2 THEN 'Por categoría' WHEN 3 THEN 'Total' END AS Nivel
FROM DetallePedidos d
JOIN Pedidos    pe ON pe.PedidoID   = d.PedidoID
JOIN Productos  pr ON pr.ProductoID = d.ProductoID
JOIN Categorias c  ON c.CategoriaID = pr.CategoriaID
WHERE pe.Estado <> 'Cancelado'
GROUP BY GROUPING SETS ((YEAR(pe.FechaPedido)), (c.NombreCategoria), ())
ORDER BY GROUPING_ID(YEAR(pe.FechaPedido), c.NombreCategoria), Anio, c.NombreCategoria;
