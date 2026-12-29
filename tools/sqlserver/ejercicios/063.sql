-- Ejercicio 63 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER FUNCTION dbo.fn_PedidosCliente (@ClienteID INT, @Desde DATE, @Hasta DATE)
RETURNS TABLE
AS
RETURN (
    SELECT PedidoID, FechaPedido, Estado, Total
    FROM dbo.Pedidos
    WHERE ClienteID = @ClienteID
      AND FechaPedido >= @Desde
      AND FechaPedido <  DATEADD(DAY, 1, @Hasta)
);
GO
SELECT * FROM dbo.fn_PedidosCliente(81, '2024-01-01', '2024-12-31') ORDER BY FechaPedido;
SELECT c.ClienteID, c.Nombre, c.Apellido, f.PedidoID, f.FechaPedido, f.Total
FROM Clientes c
JOIN TiposCliente t ON t.TipoClienteID = c.TipoClienteID
CROSS APPLY dbo.fn_PedidosCliente(c.ClienteID, '2024-12-01', '2024-12-31') f
WHERE t.NombreTipo = 'Corporativo'
ORDER BY f.FechaPedido;
