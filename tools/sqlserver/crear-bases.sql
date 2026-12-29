-- Las 5 bases del dominio Musa, una por contexto (D3), en la única instancia de SQL Server (D2).
-- Las 4 de contexto llevan nombre en inglés (punto 3 de la spec, 29/12/2026). musa_reportes conserva el español porque
-- los 89 ejercicios de SQLDeep usan esos nombres de tablas y columnas.
-- Idempotente: levantar.sh lo corre en cada arranque. Las tablas y los datos los crea contextos/cargar.sh.
SET NOCOUNT ON;
-- Tope de memoria (29/12/2026): por defecto SQL Server toma hasta el 80 % de la memoria que ve, es decir, de los 4 GB de
-- la VM de Docker, y con los 89 ejercicios creció hasta que el sistema lo mató (OOMKilled). 1 GB de caché basta para
-- 1 020 filas y deja sitio al resto del núcleo. Idempotente.
IF (SELECT CAST(value_in_use AS INT) FROM sys.configurations WHERE name = N'max server memory (MB)') <> 1024
BEGIN
    EXEC sp_configure 'show advanced options', 1; RECONFIGURE;
    EXEC sp_configure 'max server memory (MB)', 1024; RECONFIGURE;
END
IF DB_ID(N'musa_catalog')      IS NULL CREATE DATABASE musa_catalog;
IF DB_ID(N'musa_sales')        IS NULL CREATE DATABASE musa_sales;
IF DB_ID(N'musa_customers')    IS NULL CREATE DATABASE musa_customers;
IF DB_ID(N'musa_organization') IS NULL CREATE DATABASE musa_organization;
IF DB_ID(N'musa_reportes')     IS NULL CREATE DATABASE musa_reportes;
SELECT name FROM sys.databases WHERE name LIKE N'musa[_]%' ORDER BY name;
