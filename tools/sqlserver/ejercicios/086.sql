-- Ejercicio 86 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Gasto AS (
    SELECT ClienteID, SUM(Total) AS Gastado
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
    GROUP BY ClienteID
), Acum AS (
    SELECT ClienteID, Gastado,
           ROW_NUMBER() OVER (ORDER BY Gastado DESC, ClienteID) AS Posicion,
           COUNT(*) OVER () AS TotalClientes,
           100.0 * SUM(Gastado) OVER (ORDER BY Gastado DESC, ClienteID ROWS UNBOUNDED PRECEDING)
                 / SUM(Gastado) OVER () AS PctAcumulado
    FROM Gasto
)
SELECT MIN(Posicion) AS ClientesNecesarios,
       MAX(TotalClientes) AS TotalClientes,
       CAST(100.0 * MIN(Posicion) / MAX(TotalClientes) AS DECIMAL(5,2)) AS PctClientes
FROM Acum
WHERE PctAcumulado >= 80;
