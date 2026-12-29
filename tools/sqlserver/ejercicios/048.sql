-- Ejercicio 48 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Ventas AS (
    SELECT c.NombreCategoria, SUM(d.Cantidad * d.PrecioUnitario) AS Importe
    FROM DetallePedidos d
    JOIN Pedidos    pe ON pe.PedidoID   = d.PedidoID
    JOIN Productos  pr ON pr.ProductoID = d.ProductoID
    JOIN Categorias c  ON c.CategoriaID = pr.CategoriaID
    WHERE pe.Estado <> 'Cancelado'
    GROUP BY c.NombreCategoria
)
SELECT NombreCategoria, Importe,
       CAST(100.0 * Importe / SUM(Importe) OVER () AS DECIMAL(5,2)) AS Porcentaje
FROM Ventas
ORDER BY Importe DESC;
