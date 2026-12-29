-- Ejercicio 43 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Unidades AS (
    SELECT c.NombreCategoria, pr.NombreProducto, SUM(d.Cantidad) AS Unidades
    FROM DetallePedidos d
    JOIN Productos  pr ON pr.ProductoID = d.ProductoID
    JOIN Categorias c  ON c.CategoriaID = pr.CategoriaID
    GROUP BY c.NombreCategoria, pr.NombreProducto
), Rk AS (
    SELECT *, DENSE_RANK() OVER (PARTITION BY NombreCategoria ORDER BY Unidades DESC) AS Puesto
    FROM Unidades
)
SELECT NombreCategoria, Puesto, NombreProducto, Unidades
FROM Rk
WHERE Puesto <= 3
ORDER BY NombreCategoria, Puesto;
