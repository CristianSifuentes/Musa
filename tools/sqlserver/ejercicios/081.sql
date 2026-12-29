-- Ejercicio 81 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SET LANGUAGE Spanish;
WITH Dias AS (
    SELECT CAST('2024-12-01' AS DATE) AS Dia
    UNION ALL
    SELECT DATEADD(DAY, 1, Dia) FROM Dias WHERE Dia < '2024-12-31'
)
SELECT d.Dia,
       DATENAME(WEEKDAY, d.Dia)  AS DiaSemana,
       COUNT(p.PedidoID)         AS Pedidos,
       ISNULL(SUM(p.Total), 0)   AS Ventas
FROM Dias d
LEFT JOIN Pedidos p
       ON p.FechaPedido >= d.Dia
      AND p.FechaPedido <  DATEADD(DAY, 1, d.Dia)
      AND p.Estado <> 'Cancelado'
GROUP BY d.Dia
ORDER BY d.Dia
OPTION (MAXRECURSION 400);
