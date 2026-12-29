-- Ejercicio 65 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER PROCEDURE dbo.usp_ResumenCliente
    @ClienteID    INT,
    @NumPedidos   INT           OUTPUT,
    @TotalGastado DECIMAL(12,2) OUTPUT,
    @UltimoPedido DATETIME2(0)  OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT @NumPedidos   = COUNT(*),
           @TotalGastado = ISNULL(SUM(Total), 0),
           @UltimoPedido = MAX(FechaPedido)
    FROM dbo.Pedidos
    WHERE ClienteID = @ClienteID AND Estado <> 'Cancelado';
END;
GO
DECLARE @n INT, @t DECIMAL(12,2), @u DATETIME2(0);
EXEC dbo.usp_ResumenCliente @ClienteID = 33,
     @NumPedidos = @n OUTPUT, @TotalGastado = @t OUTPUT, @UltimoPedido = @u OUTPUT;
SELECT @n AS NumPedidos, @t AS TotalGastado, @u AS UltimoPedido;
