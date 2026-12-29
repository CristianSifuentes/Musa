-- Las 5 bases del dominio Musa, una por contexto (D3), en la única instancia de SQL Server (D2). Vacías: las tablas y los
-- datos llegan con el paso 2 (Datos). Idempotente: levantar.sh lo corre en cada arranque.
SET NOCOUNT ON;
IF DB_ID(N'musa_catalogo')     IS NULL CREATE DATABASE musa_catalogo;
IF DB_ID(N'musa_ventas')       IS NULL CREATE DATABASE musa_ventas;
IF DB_ID(N'musa_clientes')     IS NULL CREATE DATABASE musa_clientes;
IF DB_ID(N'musa_organizacion') IS NULL CREATE DATABASE musa_organizacion;
IF DB_ID(N'musa_reportes')     IS NULL CREATE DATABASE musa_reportes;
SELECT name FROM sys.databases WHERE name LIKE N'musa[_]%' ORDER BY name;
