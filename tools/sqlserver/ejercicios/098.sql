-- Ejercicio 98 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DECLARE @json NVARCHAR(MAX) = (
    SELECT p.PedidoID, p.FechaPedido, p.Estado, p.Total,
           JSON_QUERY((SELECT c.Nombre, c.Apellido, c.Email
                       FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)) AS Cliente,
           (SELECT pr.NombreProducto AS Producto, d.Cantidad, d.PrecioUnitario
            FROM DetallePedidos d
            JOIN Productos pr ON pr.ProductoID = d.ProductoID
            WHERE d.PedidoID = p.PedidoID
            FOR JSON PATH) AS Lineas
    FROM Pedidos p
    JOIN Clientes c ON c.ClienteID = p.ClienteID
    WHERE p.PedidoID = 1
    FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
);
SELECT JSON_VALUE(@json, '$.Cliente.Email') AS EmailCliente,
       ISJSON(@json) AS EsJSONValido;
SELECT j.Producto, j.Cantidad, j.PrecioUnitario,
       j.Cantidad * j.PrecioUnitario AS Subtotal
FROM OPENJSON(@json, '$.Lineas')
WITH (Producto NVARCHAR(120) '$.Producto',
      Cantidad INT            '$.Cantidad',
      PrecioUnitario DECIMAL(10,2) '$.PrecioUnitario') j;
