-- Ejercicio 17 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT PedidoID, ClienteID, FechaPedido, Estado, Total
FROM Pedidos
WHERE FechaPedido >= '2024-12-01'
  AND FechaPedido <  '2025-01-01'
ORDER BY FechaPedido;
