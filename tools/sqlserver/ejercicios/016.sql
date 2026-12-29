-- Ejercicio 16 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT TOP (10) NombreProducto, Precio, Stock,
       Precio * Stock AS ValorInventario
FROM Productos
ORDER BY ValorInventario DESC;
