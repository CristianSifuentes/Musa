-- Ejercicio 29 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT c.ClienteID, c.Nombre, c.Apellido, c.FechaRegistro
FROM Clientes c
LEFT JOIN Pedidos p ON p.ClienteID = c.ClienteID
WHERE p.PedidoID IS NULL
ORDER BY c.ClienteID;
