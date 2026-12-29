-- Ejercicio 24 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT COUNT(*)     AS Pedidos,
       SUM(p.Total) AS TotalVendido
FROM Pedidos p
JOIN Sucursales s ON s.SucursalID = p.SucursalID
WHERE s.NombreSucursal <> 'Sucursal Palermo';
