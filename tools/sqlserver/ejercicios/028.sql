-- Ejercicio 28 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT c.ClienteID, c.Nombre, c.Apellido, COUNT(*) AS Pedidos
FROM Pedidos p
JOIN Clientes c ON c.ClienteID = p.ClienteID
GROUP BY c.ClienteID, c.Nombre, c.Apellido
HAVING COUNT(*) > 4
ORDER BY Pedidos DESC, c.ClienteID;
