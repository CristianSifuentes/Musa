-- Ejercicio 100 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER PROCEDURE dbo.usp_ReporteMensual
    @Anio INT,
    @Mes  INT
AS
BEGIN
    SET NOCOUNT ON;
    IF @Mes NOT BETWEEN 1 AND 12
        THROW 50010, N'Mes inválido: debe estar entre 1 y 12.', 1;
    DECLARE @Ini DATE = DATEFROMPARTS(@Anio, @Mes, 1);
    DECLARE @Fin DATE = DATEADD(MONTH, 1, @Ini);
    DECLARE @IniAnt DATE = DATEADD(MONTH, -1, @Ini);
    -- 1) KPIs
    SELECT COUNT(*)                            AS Pedidos,
           SUM(Total)                          AS Ventas,
           CAST(AVG(Total) AS DECIMAL(12,2))   AS TicketPromedio,
           COUNT(DISTINCT ClienteID)           AS Clientes,
           (SELECT COUNT(*) FROM (
                SELECT ClienteID FROM dbo.Pedidos
                WHERE Estado <> N'Cancelado'
                GROUP BY ClienteID
                HAVING MIN(FechaPedido) >= @Ini AND MIN(FechaPedido) < @Fin) n) AS ClientesNuevos
    FROM dbo.Pedidos
    WHERE Estado <> N'Cancelado' AND FechaPedido >= @Ini AND FechaPedido < @Fin;
    -- 2) Top 3 sucursales vs mes anterior
    WITH V AS (
        SELECT SucursalID,
               SUM(CASE WHEN FechaPedido >= @Ini THEN Total ELSE 0 END) AS Actual,
               SUM(CASE WHEN FechaPedido <  @Ini THEN Total ELSE 0 END) AS Anterior
        FROM dbo.Pedidos
        WHERE Estado <> N'Cancelado' AND FechaPedido >= @IniAnt AND FechaPedido < @Fin
        GROUP BY SucursalID
    )
    SELECT TOP (3) s.NombreSucursal, V.Actual, V.Anterior,
           CAST(100.0 * (V.Actual - V.Anterior) / NULLIF(V.Anterior, 0) AS DECIMAL(8,2)) AS 
VariacionPct
    FROM V
    JOIN dbo.Sucursales s ON s.SucursalID = V.SucursalID
    ORDER BY V.Actual DESC;
    -- 3) Top 5 productos con participación
    WITH P AS (
        SELECT pr.NombreProducto, SUM(d.Cantidad * d.PrecioUnitario) AS Importe
        FROM dbo.DetallePedidos d
        JOIN dbo.Pedidos   pe ON pe.PedidoID   = d.PedidoID
        JOIN dbo.Productos pr ON pr.ProductoID = d.ProductoID
        WHERE pe.Estado <> N'Cancelado' AND pe.FechaPedido >= @Ini AND pe.FechaPedido < @Fin
        GROUP BY pr.NombreProducto
    )
    SELECT TOP (5) NombreProducto, Importe,
           CAST(100.0 * Importe / SUM(Importe) OVER () AS DECIMAL(5,2)) AS ParticipacionPct
    FROM P
    ORDER BY Importe DESC;
END;
GO
EXEC dbo.usp_ReporteMensual @Anio = 2024, @Mes = 2;
