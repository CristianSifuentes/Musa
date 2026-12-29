-- Ejercicio 61 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER VIEW dbo.vw_VentasDetalle AS
SELECT pe.PedidoID, pe.FechaPedido, pe.Estado,
       c.ClienteID, CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente,
       s.NombreSucursal AS Sucursal, pa.NombrePais AS PaisSucursal,
       pr.NombreProducto AS Producto, ca.NombreCategoria AS Categoria,
       d.Cantidad, d.PrecioUnitario,
       d.Cantidad * d.PrecioUnitario AS Subtotal
FROM DetallePedidos d
JOIN Pedidos    pe ON pe.PedidoID    = d.PedidoID
JOIN Clientes   c  ON c.ClienteID    = pe.ClienteID
JOIN Sucursales s  ON s.SucursalID   = pe.SucursalID
JOIN Paises     pa ON pa.PaisID      = s.PaisID
JOIN Productos  pr ON pr.ProductoID  = d.ProductoID
JOIN Categorias ca ON ca.CategoriaID = pr.CategoriaID;
GO
SELECT Categoria, SUM(Subtotal) AS Ventas
FROM dbo.vw_VentasDetalle
WHERE Estado <> 'Cancelado'
GROUP BY Categoria
ORDER BY Ventas DESC;
