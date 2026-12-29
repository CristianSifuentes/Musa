-- Ejercicio 40 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT TOP (10) c.ClienteID, c.Nombre, c.Apellido, c.FechaRegistro,
       MIN(p.FechaPedido) AS PrimerPedido,
       DATEDIFF(DAY, c.FechaRegistro, MIN(p.FechaPedido)) AS Dias
FROM Clientes c
JOIN Pedidos p ON p.ClienteID = c.ClienteID
GROUP BY c.ClienteID, c.Nombre, c.Apellido, c.FechaRegistro
ORDER BY Dias;
