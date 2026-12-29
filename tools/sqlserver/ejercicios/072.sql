-- Ejercicio 72 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER PROCEDURE dbo.usp_CrearPedido
    @ClienteID INT, @SucursalID INT, @EmpleadoID INT,
    @ProductoID INT, @Cantidad INT,
    @PedidoID INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;           -- cualquier error deshace toda la transacción
    BEGIN TRY
        BEGIN TRAN;
        DECLARE @Precio DECIMAL(10,2);
        UPDATE dbo.Productos
        SET Stock = Stock - @Cantidad, @Precio = Precio
        WHERE ProductoID = @ProductoID AND Activo = 1 AND Stock >= @Cantidad;
        IF @@ROWCOUNT = 0
            THROW 50001, N'Producto inexistente, inactivo o sin stock suficiente.', 1;
        INSERT INTO dbo.Pedidos (ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total)
        VALUES (@ClienteID, @SucursalID, @EmpleadoID, SYSDATETIME(), N'En proceso', @Precio * 
@Cantidad);
        SET @PedidoID = SCOPE_IDENTITY();
        INSERT INTO dbo.DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
        VALUES (@PedidoID, @ProductoID, @Cantidad, @Precio);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;                   -- relanza el error original al que llamó
    END CATCH
END;
GO
DECLARE @id INT;
EXEC dbo.usp_CrearPedido 7, 8, 8, 21, 1, @id OUTPUT;
SELECT @id AS PedidoCreado;
BEGIN TRY
    EXEC dbo.usp_CrearPedido 7, 8, 8, 14, 999, @id OUTPUT;
END TRY
BEGIN CATCH
    SELECT ERROR_NUMBER() AS Numero, ERROR_MESSAGE() AS Mensaje;
END CATCH;
