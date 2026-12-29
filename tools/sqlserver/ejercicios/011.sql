-- Ejercicio 11 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT NombreProducto, Precio
FROM Productos
WHERE Precio BETWEEN 50 AND 150
ORDER BY Precio;
