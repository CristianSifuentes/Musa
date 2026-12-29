-- Ejercicio 44 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Mensual AS (
    SELECT DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1) AS Mes,
           SUM(Total) AS Ventas
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
      AND FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01'
    GROUP BY DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1)
)
SELECT Mes, Ventas,
       SUM(Ventas) OVER (ORDER BY Mes ROWS UNBOUNDED PRECEDING) AS Acumulado
FROM Mensual
ORDER BY Mes;
