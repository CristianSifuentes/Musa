-- Un usuario de SQL Server por contexto, con permisos SOLO en su base (D3, paso 2.7). Es lo que usarán los servicios;
-- sa queda para administrar (esquema, cargas, verificación).
--   musa_<contexto>_app  en musa_<contexto>: leer y escribir datos (db_datareader + db_datawriter). Sin DDL: el esquema
--                        cambia por migraciones, no desde el servicio.
--   musa_ventas_app      además: pedir IDs a las dos secuencias de Ventas (D8).
--   musa_reportes_app    en musa_reportes: SOLO leer. La escritura de la proyección tendrá su propio usuario cuando exista.
-- Ninguno tiene acceso a las otras bases ni a musa_referencia. Las contraseñas llegan como variables de sqlcmd desde el
-- entorno ($(SCATTERED_SQL_…), del .env). Idempotente: crea lo que falta y, si el login existe, le pone la contraseña
-- del .env.
SET NOCOUNT ON;
DECLARE @usuarios TABLE (Contexto SYSNAME, Clave NVARCHAR(128), SoloLectura BIT);
INSERT @usuarios VALUES
    (N'catalogo',     N'$(SCATTERED_SQL_CATALOGO_PASSWORD)',     0),
    (N'ventas',       N'$(SCATTERED_SQL_VENTAS_PASSWORD)',       0),
    (N'clientes',     N'$(SCATTERED_SQL_CLIENTES_PASSWORD)',     0),
    (N'organizacion', N'$(SCATTERED_SQL_ORGANIZACION_PASSWORD)', 0),
    (N'reportes',     N'$(SCATTERED_SQL_REPORTES_PASSWORD)',     1);

DECLARE @ctx SYSNAME, @clave NVARCHAR(128), @lectura BIT, @login SYSNAME, @base SYSNAME, @sql NVARCHAR(MAX);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT Contexto, Clave, SoloLectura FROM @usuarios;
OPEN c; FETCH NEXT FROM c INTO @ctx, @clave, @lectura;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @login = CONCAT(N'musa_', @ctx, N'_app'); SET @base = CONCAT(N'musa_', @ctx);
    IF SUSER_ID(@login) IS NULL
        SET @sql = CONCAT(N'CREATE LOGIN ', QUOTENAME(@login), N' WITH PASSWORD = ', QUOTENAME(@clave, ''''),
                          N', DEFAULT_DATABASE = ', QUOTENAME(@base), N', CHECK_POLICY = ON;');
    ELSE
        SET @sql = CONCAT(N'ALTER LOGIN ', QUOTENAME(@login), N' WITH PASSWORD = ', QUOTENAME(@clave, ''''), N';');
    EXEC (@sql);
    SET @sql = CONCAT(N'USE ', QUOTENAME(@base), N';
        IF USER_ID(', QUOTENAME(@login, ''''), N') IS NULL CREATE USER ', QUOTENAME(@login), N' FOR LOGIN ', QUOTENAME(@login), N';
        ALTER ROLE db_datareader ADD MEMBER ', QUOTENAME(@login), N';',
        CASE WHEN @lectura = 0 THEN CONCAT(N'ALTER ROLE db_datawriter ADD MEMBER ', QUOTENAME(@login), N';') ELSE N'' END,
        CASE WHEN @ctx = N'ventas' THEN CONCAT(N'GRANT UPDATE ON OBJECT::dbo.PedidoID_Secuencia TO ', QUOTENAME(@login),
            N'; GRANT UPDATE ON OBJECT::dbo.DetalleID_Secuencia TO ', QUOTENAME(@login), N';') ELSE N'' END);
    EXEC (@sql);
    PRINT CONCAT(@login, N' → ', @base, CASE WHEN @lectura = 1 THEN N' (solo lectura)' ELSE N' (lectura y escritura)' END);
    FETCH NEXT FROM c INTO @ctx, @clave, @lectura;
END
CLOSE c; DEALLOCATE c;
