-- Ejercicio 80 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE NONCLUSTERED INDEX IX_Pedidos_Cliente_Fecha
    ON dbo.Pedidos (ClienteID, FechaPedido)
    INCLUDE (Estado, Total);
CREATE NONCLUSTERED INDEX IX_Pedidos_EnProceso
    ON dbo.Pedidos (FechaPedido)
    INCLUDE (ClienteID, Total)
    WHERE Estado = N'En proceso';
SET STATISTICS IO ON;
SELECT PedidoID, FechaPedido, Estado, Total
FROM dbo.Pedidos
WHERE ClienteID = 81
  AND FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01';
SET STATISTICS IO OFF;
SELECT i.name, i.type_desc, i.has_filter, i.filter_definition
FROM sys.indexes i
WHERE i.object_id = OBJECT_ID('dbo.Pedidos');
