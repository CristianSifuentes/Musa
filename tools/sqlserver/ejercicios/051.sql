-- Ejercicio 51 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT c.ClienteID, c.Nombre, c.Apellido
FROM Clientes c
WHERE EXISTS (
        SELECT 1 FROM Pedidos p
        JOIN DetallePedidos d  ON d.PedidoID = p.PedidoID
        JOIN Productos pr      ON pr.ProductoID = d.ProductoID
        JOIN Categorias ca     ON ca.CategoriaID = pr.CategoriaID
        WHERE p.ClienteID = c.ClienteID AND ca.NombreCategoria = N'Pintura')
  AND NOT EXISTS (
        SELECT 1 FROM Pedidos p
        JOIN DetallePedidos d  ON d.PedidoID = p.PedidoID
        JOIN Productos pr      ON pr.ProductoID = d.ProductoID
        JOIN Categorias ca     ON ca.CategoriaID = pr.CategoriaID
        WHERE p.ClienteID = c.ClienteID AND ca.NombreCategoria = N'Libros de Arte')
ORDER BY c.ClienteID;
