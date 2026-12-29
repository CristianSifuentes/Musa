-- Ejercicio 94 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH R AS (
    SELECT ClienteID,
           SUM(CASE WHEN FechaPedido >= '2023-01-01' AND FechaPedido < '2024-01-01' THEN 1 ELSE 0 END) 
AS Pedidos2023,
           MAX(FechaPedido) AS UltimoPedido,
           SUM(Total)       AS LTV
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
    GROUP BY ClienteID
)
SELECT c.ClienteID, c.Nombre, c.Apellido, c.Email,
       R.Pedidos2023, R.UltimoPedido, R.LTV
FROM R
JOIN Clientes c ON c.ClienteID = R.ClienteID
WHERE R.Pedidos2023 >= 2
  AND R.UltimoPedido < '2024-07-01'
ORDER BY R.LTV DESC;
