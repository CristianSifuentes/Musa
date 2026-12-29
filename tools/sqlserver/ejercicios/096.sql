-- Ejercicio 96 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
-- 1) OFFSET / FETCH: página 3
SELECT PedidoID, FechaPedido, Total
FROM Pedidos
ORDER BY FechaPedido DESC, PedidoID DESC
OFFSET 20 ROWS FETCH NEXT 10 ROWS ONLY;
-- 2) Keyset: necesito el último registro de la página 2
DECLARE @UltFecha DATETIME2(0), @UltID INT;
SELECT @UltFecha = FechaPedido, @UltID = PedidoID
FROM Pedidos
ORDER BY FechaPedido DESC, PedidoID DESC
OFFSET 19 ROWS FETCH NEXT 1 ROWS ONLY;
SELECT TOP (10) PedidoID, FechaPedido, Total
FROM Pedidos
WHERE FechaPedido < @UltFecha
   OR (FechaPedido = @UltFecha AND PedidoID < @UltID)
ORDER BY FechaPedido DESC, PedidoID DESC;
