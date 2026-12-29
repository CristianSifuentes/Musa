-- Ejercicio 23 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT p.PedidoID, p.FechaPedido, p.Total,
       CONCAT(e.Nombre, ' ', e.Apellido) AS Empleado, e.Cargo
FROM Pedidos p
JOIN Empleados e ON e.EmpleadoID = p.EmpleadoID
WHERE p.ClienteID = 100
ORDER BY p.FechaPedido;
