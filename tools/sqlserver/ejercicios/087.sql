-- Ejercicio 87 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT DISTINCT s.NombreSucursal,
       PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY p.Total)
           OVER (PARTITION BY p.SucursalID) AS Mediana,
       CAST(AVG(p.Total) OVER (PARTITION BY p.SucursalID) AS DECIMAL(12,2)) AS Promedio
FROM Pedidos p
JOIN Sucursales s ON s.SucursalID = p.SucursalID
WHERE p.Estado <> 'Cancelado'
ORDER BY Mediana DESC;
