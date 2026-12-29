-- Ejercicio 74 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE TABLE dbo.AuditoriaPrecios (
    AuditoriaID    INT IDENTITY PRIMARY KEY,
    ProductoID     INT NOT NULL,
    PrecioAnterior DECIMAL(10,2) NOT NULL,
    PrecioNuevo    DECIMAL(10,2) NOT NULL,
    Usuario        SYSNAME      NOT NULL DEFAULT SUSER_SNAME(),
    Fecha          DATETIME2(0) NOT NULL DEFAULT SYSDATETIME()
);
GO
CREATE OR ALTER TRIGGER dbo.trg_Productos_AuditarPrecio
ON dbo.Productos
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(Precio) RETURN;
    INSERT INTO dbo.AuditoriaPrecios (ProductoID, PrecioAnterior, PrecioNuevo)
    SELECT d.ProductoID, d.Precio, i.Precio
    FROM deleted d
    JOIN inserted i ON i.ProductoID = d.ProductoID
    WHERE d.Precio <> i.Precio;
END;
GO
UPDATE Productos SET Precio = Precio * 1.05 WHERE CategoriaID = 4;
SELECT ProductoID, PrecioAnterior, PrecioNuevo, Usuario FROM dbo.AuditoriaPrecios;
-- Limpieza:
-- DROP TRIGGER dbo.trg_Productos_AuditarPrecio; DROP TABLE dbo.AuditoriaPrecios;
