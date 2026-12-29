-- Ejercicio 75 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
UPDATE pr
SET Precio = CAST(pr.Precio * 1.10 AS DECIMAL(10,2))
OUTPUT inserted.ProductoID,
       inserted.NombreProducto,
       deleted.Precio  AS PrecioAntes,
       inserted.Precio AS PrecioDespues
FROM Productos pr
JOIN Categorias c ON c.CategoriaID = pr.CategoriaID
WHERE c.NombreCategoria = N'Ilustración y Láminas';
