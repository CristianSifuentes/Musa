-- Ejercicio 41 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH VentasSucursal AS (
    SELECT SucursalID, SUM(Total) AS Ventas
    FROM Pedidos
    WHERE Estado <> 'Cancelado'
    GROUP BY SucursalID
)
SELECT s.NombreSucursal, v.Ventas
FROM VentasSucursal v
JOIN Sucursales s ON s.SucursalID = v.SucursalID
WHERE v.Ventas > (SELECT AVG(Ventas) FROM VentasSucursal)
ORDER BY v.Ventas DESC;
