-- Ejercicio 8 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT PedidoID, FechaPedido, Estado, Total
FROM Pedidos
WHERE ClienteID = 81
  AND FechaPedido >= '2024-01-01'
  AND FechaPedido <  '2024-10-01'
ORDER BY FechaPedido;
