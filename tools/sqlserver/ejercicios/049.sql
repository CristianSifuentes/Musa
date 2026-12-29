-- Ejercicio 49 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Gasto AS (
    SELECT ClienteID, SUM(Total) AS Gastado
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
    GROUP BY ClienteID
), Cuartil AS (
    SELECT *, NTILE(4) OVER (ORDER BY Gastado DESC) AS Q
    FROM Gasto
)
SELECT Q, COUNT(*) AS Clientes, MIN(Gastado) AS Minimo, MAX(Gastado) AS Maximo
FROM Cuartil
GROUP BY Q
ORDER BY Q;
