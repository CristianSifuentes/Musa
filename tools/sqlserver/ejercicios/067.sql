-- Ejercicio 67 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DECLARE @Top TABLE (ProductoID INT PRIMARY KEY, Unidades INT NOT NULL);
INSERT INTO @Top (ProductoID, Unidades)
SELECT TOP (10) ProductoID, SUM(Cantidad)
FROM DetallePedidos
GROUP BY ProductoID
ORDER BY SUM(Cantidad) DESC;
SELECT pr.NombreProducto, t.Unidades, pr.Stock,
       CASE WHEN pr.Stock < t.Unidades THEN 'Reponer' ELSE 'OK' END AS Estado
FROM @Top t
JOIN Productos pr ON pr.ProductoID = t.ProductoID
ORDER BY t.Unidades DESC;
