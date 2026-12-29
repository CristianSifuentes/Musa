-- Ejercicio 95 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER PROCEDURE dbo.usp_ReservarStock
    @ProductoID INT,
    @Cantidad   INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Productos
    SET Stock = Stock - @Cantidad
    WHERE ProductoID = @ProductoID
      AND Stock >= @Cantidad;          -- verificar y descontar en UNA sentencia
    IF @@ROWCOUNT = 0
        THROW 50002, N'Stock insuficiente: reserva rechazada.', 1;
END;
GO
SELECT Stock AS StockInicial FROM Productos WHERE ProductoID = 14;
EXEC dbo.usp_ReservarStock @ProductoID = 14, @Cantidad = 5;
BEGIN TRY
    EXEC dbo.usp_ReservarStock @ProductoID = 14, @Cantidad = 100;
END TRY
BEGIN CATCH
    SELECT ERROR_NUMBER() AS Numero, ERROR_MESSAGE() AS Mensaje;
END CATCH;
SELECT Stock AS StockFinal FROM Productos WHERE ProductoID = 14;
