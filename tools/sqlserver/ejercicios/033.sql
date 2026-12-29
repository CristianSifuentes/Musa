-- Ejercicio 33 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT Rango, COUNT(*) AS Productos
FROM (
    SELECT CASE
             WHEN Precio < 50   THEN 'Económico'
             WHEN Precio <= 300 THEN 'Medio'
             ELSE 'Premium'
           END AS Rango
    FROM Productos
) t
GROUP BY Rango
ORDER BY Productos DESC;
