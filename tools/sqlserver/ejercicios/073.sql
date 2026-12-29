-- Ejercicio 73 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER TRIGGER dbo.trg_Detalle_DescontarStock
ON dbo.DetallePedidos
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE pr
    SET Stock = pr.Stock - i.Cantidad
    FROM dbo.Productos pr
    JOIN (SELECT ProductoID, SUM(Cantidad) AS Cantidad
          FROM inserted GROUP BY ProductoID) i
      ON i.ProductoID = pr.ProductoID;
END;
GO
SELECT Stock AS StockAntes FROM Productos WHERE ProductoID = 21;
INSERT INTO DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
SELECT TOP (1) p.PedidoID, 21, 3, 14.99
FROM Pedidos p
WHERE NOT EXISTS (SELECT 1 FROM DetallePedidos d WHERE d.PedidoID = p.PedidoID AND d.ProductoID = 21)
ORDER BY p.PedidoID;
SELECT Stock AS StockDespues FROM Productos WHERE ProductoID = 21;
DROP TRIGGER dbo.trg_Detalle_DescontarStock;
