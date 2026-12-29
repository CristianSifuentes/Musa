-- Ejercicio 32 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT YEAR(FechaPedido)  AS Anio,
       MONTH(FechaPedido) AS Mes,
       COUNT(*)           AS Pedidos,
       SUM(Total)         AS Ventas
FROM Pedidos
WHERE FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01'
GROUP BY YEAR(FechaPedido), MONTH(FechaPedido)
ORDER BY Anio, Mes;
