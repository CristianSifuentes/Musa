-- Ejercicio 68 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DECLARE @ProductoID INT = 14,
        @Stock INT,
        @Nombre NVARCHAR(120);
SELECT @Stock = Stock, @Nombre = NombreProducto
FROM Productos
WHERE ProductoID = @ProductoID;
IF @Stock IS NULL
    PRINT 'No existe';
ELSE IF @Stock < 20
    PRINT CONCAT('Reponer: ', @Nombre, ' (stock ', @Stock, ')');
ELSE
    PRINT CONCAT('OK: ', @Nombre);
-- Versión basada en conjuntos (la preferida):
SELECT ProductoID, NombreProducto, Stock
FROM Productos
WHERE Stock < 20
ORDER BY Stock;
