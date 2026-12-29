-- Ejercicio 22 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT c.NombreCategoria, p.NombreProducto, p.Precio
FROM Productos p
JOIN Categorias c ON c.CategoriaID = p.CategoriaID
ORDER BY c.NombreCategoria, p.Precio DESC;
