-- Ejercicio 88 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Stats AS (
    SELECT PedidoID, SucursalID, Total,
           AVG(Total)   OVER (PARTITION BY SucursalID) AS Media,
           STDEV(Total) OVER (PARTITION BY SucursalID) AS Desv
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
)
SELECT PedidoID, SucursalID, Total,
       CAST(Media AS DECIMAL(12,2)) AS Media,
       CAST(Desv  AS DECIMAL(12,2)) AS Desviacion,
       CAST((Total - Media) / NULLIF(Desv, 0) AS DECIMAL(6,2)) AS ZScore
FROM Stats
WHERE Total > Media + 2 * Desv
ORDER BY ZScore DESC;
