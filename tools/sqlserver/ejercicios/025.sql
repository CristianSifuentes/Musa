-- Ejercicio 25 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT Estado, COUNT(*) AS Pedidos
FROM Pedidos
GROUP BY Estado
ORDER BY Pedidos DESC;
