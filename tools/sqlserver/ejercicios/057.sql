-- Ejercicio 57 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT CASE WHEN GROUPING(pa.NombrePais) = 1 THEN 'TOTAL GENERAL' ELSE pa.NombrePais END AS Pais,
       CASE WHEN GROUPING(pa.NombrePais) = 1 THEN ''
            WHEN GROUPING(s.NombreSucursal) = 1 THEN 'Subtotal país'
            ELSE s.NombreSucursal END AS Sucursal,
       SUM(p.Total) AS Ventas
FROM Pedidos p
JOIN Sucursales s ON s.SucursalID = p.SucursalID
JOIN Paises    pa ON pa.PaisID    = s.PaisID
WHERE p.Estado <> 'Cancelado'
GROUP BY ROLLUP (pa.NombrePais, s.NombreSucursal)
ORDER BY GROUPING(pa.NombrePais), pa.NombrePais, GROUPING(s.NombreSucursal), s.NombreSucursal;
