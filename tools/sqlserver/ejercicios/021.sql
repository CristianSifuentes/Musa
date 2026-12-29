-- Ejercicio 21 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT TOP (10) p.PedidoID, p.FechaPedido,
       CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente,
       s.NombreSucursal, p.Total
FROM Pedidos p
JOIN Clientes   c ON c.ClienteID  = p.ClienteID
JOIN Sucursales s ON s.SucursalID = p.SucursalID
ORDER BY p.FechaPedido DESC;
