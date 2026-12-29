-- Ejercicio 83 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DECLARE @Corte DATE = '2025-01-01';
DROP TABLE IF EXISTS #RFM;
WITH Base AS (
    SELECT ClienteID,
           DATEDIFF(DAY, MAX(FechaPedido), @Corte) AS Recencia,
           COUNT(*)   AS Frecuencia,
           SUM(Total) AS Monetario
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
    GROUP BY ClienteID
)
SELECT *,
       NTILE(5) OVER (ORDER BY Recencia DESC)  AS R,   -- menos días = mejor
       NTILE(5) OVER (ORDER BY Frecuencia ASC) AS F,
       NTILE(5) OVER (ORDER BY Monetario ASC)  AS M
INTO #RFM
FROM Base;
SELECT Segmento, COUNT(*) AS Clientes, SUM(Monetario) AS Gasto
FROM (
    SELECT *, CASE
        WHEN R >= 4 AND F >= 4 AND M >= 4 THEN 'Campeón'
        WHEN R <= 2 AND F >= 4            THEN 'En riesgo'
        WHEN R <= 2 AND F <= 2            THEN 'Perdido'
        WHEN R >= 4 AND F <= 2            THEN 'Nuevo'
        ELSE 'Regular' END AS Segmento
    FROM #RFM
) s
GROUP BY Segmento
ORDER BY Gasto DESC;
