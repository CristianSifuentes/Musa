-- Ejercicio 91 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Ventas AS (
    SELECT pa.NombrePais, pr.NombreProducto, SUM(d.Cantidad) AS Unidades
    FROM DetallePedidos d
    JOIN Pedidos    pe ON pe.PedidoID   = d.PedidoID
    JOIN Sucursales s  ON s.SucursalID  = pe.SucursalID
    JOIN Paises     pa ON pa.PaisID     = s.PaisID
    JOIN Productos  pr ON pr.ProductoID = d.ProductoID
    WHERE pe.Estado <> 'Cancelado'
    GROUP BY pa.NombrePais, pr.NombreProducto
), Rk AS (
    SELECT *, RANK() OVER (PARTITION BY NombrePais ORDER BY Unidades DESC) AS Puesto
    FROM Ventas
)
SELECT NombrePais, NombreProducto, Unidades
FROM Rk
WHERE Puesto = 1
ORDER BY NombrePais, NombreProducto;
