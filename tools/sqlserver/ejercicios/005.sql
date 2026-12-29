-- Ejercicio 5 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT PedidoID, FechaPedido, Total
FROM Pedidos
WHERE Estado = 'Cancelado'
ORDER BY FechaPedido DESC;
