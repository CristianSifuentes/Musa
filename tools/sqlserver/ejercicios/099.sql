-- Ejercicio 99 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE TABLE dbo.ListaPrecios (
    ProductoID  INT PRIMARY KEY,
    Precio      DECIMAL(10,2) NOT NULL,
    ValidoDesde DATETIME2 GENERATED ALWAYS AS ROW START NOT NULL,
    ValidoHasta DATETIME2 GENERATED ALWAYS AS ROW END   NOT NULL,
    PERIOD FOR SYSTEM_TIME (ValidoDesde, ValidoHasta)
)
WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = dbo.ListaPreciosHistorial));
INSERT INTO dbo.ListaPrecios (ProductoID, Precio)
SELECT ProductoID, Precio FROM Productos;
UPDATE dbo.ListaPrecios SET Precio = 2099.99 WHERE ProductoID = 1;
UPDATE dbo.ListaPrecios SET Precio = 1999.99 WHERE ProductoID = 1;
SELECT ProductoID, Precio, ValidoDesde, ValidoHasta
FROM dbo.ListaPrecios FOR SYSTEM_TIME ALL
WHERE ProductoID = 1
ORDER BY ValidoHasta;
-- Limpieza:
-- ALTER TABLE dbo.ListaPrecios SET (SYSTEM_VERSIONING = OFF);
-- DROP TABLE dbo.ListaPrecios; DROP TABLE dbo.ListaPreciosHistorial;
