-- Ejercicio 70 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DECLARE @PedidoID INT;
DECLARE @Lineas TABLE (ProductoID INT, Cantidad INT);
INSERT INTO @Lineas VALUES (21, 2), (23, 3);
BEGIN TRAN;
INSERT INTO Pedidos (ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total)
VALUES (7, 8,
        (SELECT TOP (1) EmpleadoID FROM Empleados WHERE SucursalID = 8 ORDER BY EmpleadoID),
        SYSDATETIME(), 'En proceso', 0);
SET @PedidoID = SCOPE_IDENTITY();
INSERT INTO DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
SELECT @PedidoID, l.ProductoID, l.Cantidad, pr.Precio
FROM @Lineas l
JOIN Productos pr ON pr.ProductoID = l.ProductoID;
UPDATE pr SET Stock = pr.Stock - l.Cantidad
FROM Productos pr
JOIN @Lineas l ON l.ProductoID = pr.ProductoID;
UPDATE Pedidos
SET Total = (SELECT SUM(Cantidad * PrecioUnitario) FROM DetallePedidos WHERE PedidoID = @PedidoID)
WHERE PedidoID = @PedidoID;
COMMIT;
SELECT PedidoID, ClienteID, SucursalID, EmpleadoID, Estado, Total FROM Pedidos WHERE PedidoID = 
@PedidoID;
SELECT ProductoID, Cantidad, PrecioUnitario FROM DetallePedidos WHERE PedidoID = @PedidoID;
