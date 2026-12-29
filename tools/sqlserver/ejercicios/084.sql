-- Ejercicio 84 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Primera AS (
    SELECT ClienteID, MIN(FechaPedido) AS PrimeraCompra
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
    GROUP BY ClienteID
), Actividad AS (
    SELECT DISTINCT p.ClienteID,
           DATEFROMPARTS(YEAR(pr.PrimeraCompra), (DATEPART(QUARTER, pr.PrimeraCompra) - 1) * 3 + 1, 1) 
AS Cohorte,
           DATEDIFF(QUARTER, pr.PrimeraCompra, p.FechaPedido) AS T
    FROM Pedidos p
    JOIN Primera pr ON pr.ClienteID = p.ClienteID
    WHERE p.Estado <> 'Cancelado'
)
SELECT Cohorte, [0] AS T0, [1] AS T1, [2] AS T2, [3] AS T3,
       [4] AS T4, [5] AS T5, [6] AS T6, [7] AS T7
FROM Actividad
PIVOT (COUNT(ClienteID) FOR T IN ([0],[1],[2],[3],[4],[5],[6],[7])) pv
ORDER BY Cohorte;
