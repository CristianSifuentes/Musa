-- Ejercicio 42 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Ranking AS (
    SELECT ClienteID, PedidoID, FechaPedido, Total,
           ROW_NUMBER() OVER (PARTITION BY ClienteID ORDER BY Total DESC, PedidoID) AS rn
    FROM Pedidos
)
SELECT TOP (10) ClienteID, PedidoID, FechaPedido, Total
FROM Ranking
WHERE rn = 1
ORDER BY Total DESC;
