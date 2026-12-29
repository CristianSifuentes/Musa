-- Ejercicio 56 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT NombreSucursal, [Completado], [Enviado], [En proceso], [Cancelado]
FROM (
    SELECT s.NombreSucursal, p.Estado, p.PedidoID
    FROM Pedidos p
    JOIN Sucursales s ON s.SucursalID = p.SucursalID
) src
PIVOT (COUNT(PedidoID) FOR Estado IN ([Completado], [Enviado], [En proceso], [Cancelado])) pv
ORDER BY NombreSucursal;
