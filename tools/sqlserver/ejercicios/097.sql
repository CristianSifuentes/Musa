-- Ejercicio 97 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios salvo una: la
-- extracción del PDF partió la cadena '2024-04-01' en dos líneas, y aquí se volvió a unir.
CREATE INDEX IX_Pedidos_FechaPedido ON dbo.Pedidos (FechaPedido) INCLUDE (Total);
-- (a)
SELECT COUNT(*) AS Mala  FROM Pedidos WHERE YEAR(FechaPedido) = 2024 AND MONTH(FechaPedido) = 3;
SELECT COUNT(*) AS Buena FROM Pedidos WHERE FechaPedido >= '2024-03-01' AND FechaPedido < '2024-04-01';
-- (b)
SELECT COUNT(*) AS Mala  FROM Clientes WHERE LEFT(Apellido, 1) = 'G';
SELECT COUNT(*) AS Buena FROM Clientes WHERE Apellido LIKE 'G%';
-- (c)
SELECT COUNT(*) AS Mala  FROM Pedidos WHERE CAST(Total AS INT) >= 1000;
SELECT COUNT(*) AS Buena FROM Pedidos WHERE Total >= 1000;
