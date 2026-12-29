-- Ejercicio 47 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Mensual AS (
    SELECT DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1) AS Mes,
           SUM(Total) AS Ventas
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
    GROUP BY DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1)
)
SELECT Mes, Ventas,
       CAST(AVG(Ventas) OVER (ORDER BY Mes ROWS BETWEEN 2 PRECEDING AND CURRENT ROW)
            AS DECIMAL(12,2)) AS PromedioMovil3M
FROM Mensual
ORDER BY Mes;
