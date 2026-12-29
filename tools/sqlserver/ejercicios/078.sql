-- Ejercicio 78 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
BEGIN TRAN;
DELETE d
FROM DetallePedidos d
JOIN Pedidos p ON p.PedidoID = d.PedidoID
WHERE p.Estado = 'Cancelado';
PRINT CONCAT('Detalles borrados: ', @@ROWCOUNT);
DELETE FROM Pedidos WHERE Estado = 'Cancelado';
PRINT CONCAT('Pedidos borrados: ', @@ROWCOUNT);
SELECT COUNT(*) AS PedidosRestantes FROM Pedidos;
ROLLBACK;   -- COMMIT para confirmar
