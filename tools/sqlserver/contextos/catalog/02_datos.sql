-- Initial Catalog data: the SQLDeep CSVs (D17) with their same IDs. Loads a table only when it is EMPTY.
-- Both go inside EXEC because 03_retiro.sql and 04_version.sql add columns the CSV does not have: outside it, SQL Server checks
-- the BULK INSERT even when it will not run, and every later start fails (see organization/02_datos.sql).
USE musa_catalog;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Categories)
    EXEC (N'BULK INSERT dbo.Categories FROM ''/tmp/csv16/02_Categorias.csv'' WITH (FORMAT=''CSV'', FIRSTROW=2, DATAFILETYPE=''widechar'', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS)');
IF NOT EXISTS (SELECT 1 FROM dbo.Products)
    EXEC (N'BULK INSERT dbo.Products FROM ''/tmp/csv16/07_Productos.csv'' WITH (FORMAT=''CSV'', FIRSTROW=2, DATAFILETYPE=''widechar'', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS)');
GO
