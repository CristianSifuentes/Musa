-- Ejercicio 62 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER FUNCTION dbo.fn_TotalCliente (@ClienteID INT)
RETURNS DECIMAL(12,2)
AS
BEGIN
    RETURN (SELECT ISNULL(SUM(Total), 0)
            FROM dbo.Pedidos
            WHERE ClienteID = @ClienteID AND Estado <> 'Cancelado');
END;
GO
SELECT TOP (5) ClienteID, Nombre, Apellido,
       dbo.fn_TotalCliente(ClienteID) AS TotalGastado
FROM Clientes
ORDER BY TotalGastado DESC;
