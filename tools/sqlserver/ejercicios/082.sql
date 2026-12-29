-- Ejercicio 82 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Meses AS (
    SELECT DISTINCT ClienteID,
           DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1) AS Mes
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
), Grupos AS (
    SELECT ClienteID, Mes,
           DATEDIFF(MONTH, '2000-01-01', Mes)
           - ROW_NUMBER() OVER (PARTITION BY ClienteID ORDER BY Mes) AS Isla
    FROM Meses
)
SELECT g.ClienteID, c.Nombre, c.Apellido,
       MIN(g.Mes) AS Desde, MAX(g.Mes) AS Hasta, COUNT(*) AS MesesSeguidos
FROM Grupos g
JOIN Clientes c ON c.ClienteID = g.ClienteID
GROUP BY g.ClienteID, c.Nombre, c.Apellido, g.Isla
HAVING COUNT(*) >= 2
ORDER BY MesesSeguidos DESC, Desde;
