-- Ejercicio 26 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT s.NombreSucursal, COUNT(*) AS Pedidos, SUM(p.Total) AS Ventas
FROM Pedidos p
JOIN Sucursales s ON s.SucursalID = p.SucursalID
WHERE p.Estado = 'Completado'
GROUP BY s.NombreSucursal
ORDER BY Ventas DESC;
