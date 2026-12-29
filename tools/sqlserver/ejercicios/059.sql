-- Ejercicio 59 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT s.NombreSucursal, t.NombreProducto, t.Unidades
FROM Sucursales s
CROSS APPLY (
    SELECT TOP (2) pr.NombreProducto, SUM(d.Cantidad) AS Unidades
    FROM Pedidos p
    JOIN DetallePedidos d  ON d.PedidoID   = p.PedidoID
    JOIN Productos      pr ON pr.ProductoID = d.ProductoID
    WHERE p.SucursalID = s.SucursalID
      AND p.Estado <> 'Cancelado'
    GROUP BY pr.NombreProducto
    ORDER BY Unidades DESC, pr.NombreProducto
) t
ORDER BY s.SucursalID, t.Unidades DESC;
