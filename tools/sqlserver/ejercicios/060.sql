-- Ejercicio 60 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT TOP (10) p.PedidoID,
       COUNT(*) AS Lineas,
       STRING_AGG(pr.NombreProducto, ', ') WITHIN GROUP (ORDER BY pr.NombreProducto) AS Productos
FROM Pedidos p
JOIN DetallePedidos d  ON d.PedidoID   = p.PedidoID
JOIN Productos      pr ON pr.ProductoID = d.ProductoID
GROUP BY p.PedidoID
ORDER BY p.PedidoID;
