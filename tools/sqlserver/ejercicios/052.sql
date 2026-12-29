-- Ejercicio 52 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT d.ProductoID
FROM DetallePedidos d JOIN Pedidos p ON p.PedidoID = d.PedidoID
WHERE p.Estado <> 'Cancelado' AND p.FechaPedido >= '2023-01-01' AND p.FechaPedido < '2024-01-01'
INTERSECT
SELECT d.ProductoID
FROM DetallePedidos d JOIN Pedidos p ON p.PedidoID = d.PedidoID
WHERE p.Estado <> 'Cancelado' AND p.FechaPedido >= '2024-01-01' AND p.FechaPedido < '2025-01-01'
ORDER BY ProductoID;
