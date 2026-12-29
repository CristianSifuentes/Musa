-- Ejercicio 85 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH PedidosPorProducto AS (
    SELECT ProductoID, COUNT(DISTINCT PedidoID) AS Pedidos
    FROM DetallePedidos
    GROUP BY ProductoID
), Pares AS (
    SELECT a.ProductoID AS A, b.ProductoID AS B, COUNT(*) AS Juntos
    FROM DetallePedidos a
    JOIN DetallePedidos b
      ON b.PedidoID = a.PedidoID
     AND b.ProductoID > a.ProductoID      -- cada par una sola vez
    GROUP BY a.ProductoID, b.ProductoID
)
SELECT TOP (10)
       pa.NombreProducto AS ProductoA,
       pb.NombreProducto AS ProductoB,
       x.Juntos,
       CAST(100.0 * x.Juntos / ppa.Pedidos AS DECIMAL(5,1)) AS ConfianzaA_B
FROM Pares x
JOIN Productos pa ON pa.ProductoID = x.A
JOIN Productos pb ON pb.ProductoID = x.B
JOIN PedidosPorProducto ppa ON ppa.ProductoID = x.A
ORDER BY x.Juntos DESC, ConfianzaA_B DESC, x.A, x.B;
