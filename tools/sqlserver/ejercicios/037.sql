-- Ejercicio 37 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT e.EmpleadoID, e.Nombre, e.Apellido, e.Cargo,
       COUNT(p.PedidoID) AS Pedidos
FROM Empleados e
LEFT JOIN Pedidos p ON p.EmpleadoID = e.EmpleadoID
GROUP BY e.EmpleadoID, e.Nombre, e.Apellido, e.Cargo
ORDER BY Pedidos DESC, e.EmpleadoID;
