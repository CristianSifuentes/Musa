-- Ejercicio 89 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
-- 1) Diagnóstico
SELECT s.NombreSucursal,
       COUNT(*) AS Pedidos,
       SUM(CASE WHEN e.SucursalID <> p.SucursalID THEN 1 ELSE 0 END) AS DeOtraSucursal,
       CAST(100.0 * SUM(CASE WHEN e.SucursalID <> p.SucursalID THEN 1 ELSE 0 END) / COUNT(*)
            AS DECIMAL(5,1)) AS Pct
FROM Pedidos p
JOIN Empleados  e ON e.EmpleadoID = p.EmpleadoID
JOIN Sucursales s ON s.SucursalID = p.SucursalID
GROUP BY s.NombreSucursal
ORDER BY Pct DESC, s.NombreSucursal;
-- 2) Regla: el par (EmpleadoID, SucursalID) del pedido debe existir en Empleados
ALTER TABLE dbo.Empleados
    ADD CONSTRAINT UQ_Empleados_Empleado_Sucursal UNIQUE (EmpleadoID, SucursalID);
ALTER TABLE dbo.Pedidos WITH NOCHECK
    ADD CONSTRAINT FK_Pedidos_EmpleadoSucursal
    FOREIGN KEY (EmpleadoID, SucursalID) REFERENCES dbo.Empleados (EmpleadoID, SucursalID);
-- 3) Prueba: el empleado 1 es de la sucursal 1, no de la 8
BEGIN TRY
    INSERT INTO Pedidos (ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total)
    VALUES (7, 8, 1, SYSDATETIME(), 'En proceso', 0);
END TRY
BEGIN CATCH
    SELECT ERROR_NUMBER() AS Numero, ERROR_MESSAGE() AS Mensaje;
END CATCH;
