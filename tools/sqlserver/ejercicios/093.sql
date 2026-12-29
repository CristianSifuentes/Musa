-- Ejercicio 93 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH M AS (
    SELECT MONTH(FechaPedido) AS Mes,
           SUM(CASE WHEN YEAR(FechaPedido) = 2023 THEN Total ELSE 0 END) AS V2023,
           SUM(CASE WHEN YEAR(FechaPedido) = 2024 THEN Total ELSE 0 END) AS V2024
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
    GROUP BY MONTH(FechaPedido)
)
SELECT Mes, V2023, V2024,
       V2024 - V2023 AS Diferencia,
       CAST(100.0 * (V2024 - V2023) / NULLIF(V2023, 0) AS DECIMAL(8,2)) AS CrecimientoPct
FROM M
ORDER BY Mes;
