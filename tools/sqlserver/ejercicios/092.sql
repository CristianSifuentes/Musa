-- Ejercicio 92 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT DISTINCT p.ClienteID,
       FIRST_VALUE(pr.NombreProducto) OVER (
           PARTITION BY p.ClienteID ORDER BY p.FechaPedido, d.DetalleID
           ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING) AS PrimerProducto,
       LAST_VALUE(pr.NombreProducto) OVER (
           PARTITION BY p.ClienteID ORDER BY p.FechaPedido, d.DetalleID
           ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING) AS UltimoProducto
FROM Pedidos p
JOIN DetallePedidos d  ON d.PedidoID   = p.PedidoID
JOIN Productos      pr ON pr.ProductoID = d.ProductoID
ORDER BY p.ClienteID;
