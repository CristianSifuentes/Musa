-- Ejercicio 66 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DROP TABLE IF EXISTS #Gasto2024;
SELECT ClienteID, COUNT(*) AS Pedidos, SUM(Total) AS Gastado
INTO #Gasto2024
FROM Pedidos
WHERE Estado <> 'Cancelado'
  AND FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01'
GROUP BY ClienteID;
CREATE CLUSTERED INDEX IX_Gasto ON #Gasto2024 (Gastado DESC);
SELECT Segmento, COUNT(*) AS Clientes, SUM(Gastado) AS Total
FROM (
    SELECT CASE WHEN Gastado >= 3000 THEN 'Alto'
                WHEN Gastado >= 1000 THEN 'Medio'
                ELSE 'Bajo' END AS Segmento, Gastado
    FROM #Gasto2024
) x
GROUP BY Segmento
ORDER BY Total DESC;
