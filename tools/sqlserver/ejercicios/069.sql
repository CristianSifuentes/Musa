-- Ejercicio 69 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
DECLARE @Meses TABLE (Mes DATE PRIMARY KEY);
DECLARE @m DATE = '2024-01-01';
WHILE @m < '2025-01-01'
BEGIN
    INSERT INTO @Meses (Mes) VALUES (@m);
    SET @m = DATEADD(MONTH, 1, @m);
END;
SELECT m.Mes,
       COUNT(p.PedidoID)     AS Pedidos,
       ISNULL(SUM(p.Total), 0) AS Ventas
FROM @Meses m
LEFT JOIN Pedidos p
       ON p.FechaPedido >= m.Mes
      AND p.FechaPedido <  DATEADD(MONTH, 1, m.Mes)
      AND p.SucursalID = 16
GROUP BY m.Mes
ORDER BY m.Mes;
