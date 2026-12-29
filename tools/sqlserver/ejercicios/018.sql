-- Ejercicio 18 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT PedidoID, ClienteID, FechaPedido, Total
FROM Pedidos
WHERE Estado = 'Completado'
  AND Total > 2000
ORDER BY Total DESC;
