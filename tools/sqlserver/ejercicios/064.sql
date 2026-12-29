-- Ejercicio 64 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
CREATE OR ALTER PROCEDURE dbo.usp_VentasPorSucursal
    @Anio INT,
    @SucursalID INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.SucursalID, s.NombreSucursal, COUNT(*) AS Pedidos, SUM(p.Total) AS Ventas
    FROM dbo.Pedidos p
    JOIN dbo.Sucursales s ON s.SucursalID = p.SucursalID
    WHERE p.Estado <> 'Cancelado'
      AND p.FechaPedido >= DATEFROMPARTS(@Anio, 1, 1)
      AND p.FechaPedido <  DATEFROMPARTS(@Anio + 1, 1, 1)
      AND (@SucursalID IS NULL OR p.SucursalID = @SucursalID)
    GROUP BY s.SucursalID, s.NombreSucursal
    ORDER BY Ventas DESC
    OPTION (RECOMPILE);
END;
GO
EXEC dbo.usp_VentasPorSucursal @Anio = 2024;
EXEC dbo.usp_VentasPorSucursal @Anio = 2024, @SucursalID = 8;
