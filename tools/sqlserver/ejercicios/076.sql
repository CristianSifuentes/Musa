-- Ejercicio 76 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE TABLE #Staging (
    CodigoProducto VARCHAR(20) PRIMARY KEY,
    NombreProducto NVARCHAR(120), CategoriaID INT,
    Precio DECIMAL(10,2), Stock INT
);
INSERT INTO #Staging VALUES
 ('PINT-002', N'Acuarela Puerto de Valparaíso',  1, 359.99,  50),
 ('LIB-005',  N'Guayasamín - Obra Esencial',     6,  19.99, 120),
 ('ILUS-005', N'Lámina Colibríes de Colombia',   8,  29.99,  80);
MERGE dbo.Productos AS t
USING #Staging AS s
   ON t.CodigoProducto = s.CodigoProducto
WHEN MATCHED AND (t.Precio <> s.Precio OR t.Stock <> s.Stock) THEN
    UPDATE SET Precio = s.Precio, Stock = s.Stock
WHEN NOT MATCHED BY TARGET THEN
    INSERT (CodigoProducto, NombreProducto, CategoriaID, Precio, Stock)
    VALUES (s.CodigoProducto, s.NombreProducto, s.CategoriaID, s.Precio, s.Stock)
OUTPUT $action AS Accion, inserted.CodigoProducto,
       deleted.Precio AS PrecioAntes, inserted.Precio AS PrecioDespues;
