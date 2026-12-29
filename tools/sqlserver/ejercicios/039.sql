-- Ejercicio 39 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT d.PedidoID, pr.NombreProducto,
       d.PrecioUnitario AS PrecioCobrado,
       pr.Precio        AS PrecioActual,
       pr.Precio - d.PrecioUnitario AS Diferencia
FROM DetallePedidos d
JOIN Productos pr ON pr.ProductoID = d.ProductoID
WHERE d.PrecioUnitario <> pr.Precio
ORDER BY ABS(pr.Precio - d.PrecioUnitario) DESC;
