-- Ejercicio 30 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT TOP (10) pr.NombreProducto, SUM(d.Cantidad) AS Unidades
FROM DetallePedidos d
JOIN Productos pr ON pr.ProductoID = d.ProductoID
GROUP BY pr.NombreProducto
ORDER BY Unidades DESC;
