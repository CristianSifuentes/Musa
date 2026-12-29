-- Ejercicio 46 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Siguiente AS (
    SELECT ClienteID, FechaPedido,
           LEAD(FechaPedido) OVER (PARTITION BY ClienteID ORDER BY FechaPedido) AS ProximoPedido
    FROM Pedidos
)
SELECT TOP (10) ClienteID,
       COUNT(*) + 1 AS Pedidos,
       AVG(DATEDIFF(DAY, FechaPedido, ProximoPedido)) AS DiasPromedio
FROM Siguiente
WHERE ProximoPedido IS NOT NULL
GROUP BY ClienteID
ORDER BY DiasPromedio, ClienteID;
