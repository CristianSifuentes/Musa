-- Ejercicio 27 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT pa.NombrePais, COUNT(*) AS Pedidos, SUM(p.Total) AS Ventas
FROM Pedidos p
JOIN Sucursales s ON s.SucursalID = p.SucursalID
JOIN Paises    pa ON pa.PaisID    = s.PaisID
WHERE p.Estado <> 'Cancelado'
GROUP BY pa.NombrePais
ORDER BY Ventas DESC;
