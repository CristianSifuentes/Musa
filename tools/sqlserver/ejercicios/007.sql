-- Ejercicio 7 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT ProductoID, NombreProducto, Precio
FROM Productos
WHERE NombreProducto LIKE N'%Óleo%';
