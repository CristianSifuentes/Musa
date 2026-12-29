-- Ejercicio 31 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT c.NombreCategoria,
       SUM(d.Cantidad * d.PrecioUnitario) AS Importe
FROM DetallePedidos d
JOIN Pedidos    pe ON pe.PedidoID   = d.PedidoID
JOIN Productos  pr ON pr.ProductoID = d.ProductoID
JOIN Categorias c  ON c.CategoriaID = pr.CategoriaID
WHERE pe.Estado <> 'Cancelado'
GROUP BY c.NombreCategoria
ORDER BY Importe DESC;
