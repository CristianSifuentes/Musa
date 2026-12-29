-- Ejercicio 77 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
-- 1) Detectar
SELECT p.PedidoID, p.Total, d.Calculado
FROM Pedidos p
JOIN (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS Calculado
      FROM DetallePedidos GROUP BY PedidoID) d ON d.PedidoID = p.PedidoID
WHERE p.Total <> d.Calculado;
-- 2) Simular un error
UPDATE Pedidos SET Total = Total + 100 WHERE PedidoID = 5;
SELECT p.PedidoID, p.Total, d.Calculado
FROM Pedidos p
JOIN (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS Calculado
      FROM DetallePedidos GROUP BY PedidoID) d ON d.PedidoID = p.PedidoID
WHERE p.Total <> d.Calculado;
-- 3) Corregir
UPDATE p
SET Total = d.Calculado
FROM Pedidos p
JOIN (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS Calculado
      FROM DetallePedidos GROUP BY PedidoID) d ON d.PedidoID = p.PedidoID
WHERE p.Total <> d.Calculado;
SELECT @@ROWCOUNT AS FilasCorregidas;
