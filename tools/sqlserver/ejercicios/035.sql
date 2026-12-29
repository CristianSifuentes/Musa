-- Ejercicio 35 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT pr.NombreProducto, d.Cantidad, d.PrecioUnitario,
       d.Cantidad * d.PrecioUnitario AS Subtotal
FROM DetallePedidos d
JOIN Productos pr ON pr.ProductoID = d.ProductoID
WHERE d.PedidoID = 1;
SELECT p.Total,
       (SELECT SUM(Cantidad * PrecioUnitario) FROM DetallePedidos WHERE PedidoID = 1) AS SumaDetalle
FROM Pedidos p
WHERE p.PedidoID = 1;
