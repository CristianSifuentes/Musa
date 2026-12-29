-- Ejercicio 45 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Mensual AS (
    SELECT DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1) AS Mes,
           SUM(Total) AS Ventas
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
      AND FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01'
    GROUP BY DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1)
)
SELECT Mes, Ventas,
       LAG(Ventas) OVER (ORDER BY Mes) AS MesAnterior,
       CAST(100.0 * (Ventas - LAG(Ventas) OVER (ORDER BY Mes))
            / NULLIF(LAG(Ventas) OVER (ORDER BY Mes), 0) AS DECIMAL(8,2)) AS VariacionPct
FROM Mensual
ORDER BY Mes;
