-- Initial Catalog data: the SQLDeep CSVs (D17) with their same IDs. Loads a table only when it is EMPTY.
-- Categories goes inside EXEC because 03_retiro.sql adds a column the CSV does not have (see organization/02_datos.sql).
USE musa_catalog;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Categories)
    EXEC (N'BULK INSERT dbo.Categories FROM ''/tmp/csv16/02_Categorias.csv'' WITH (FORMAT=''CSV'', FIRSTROW=2, DATAFILETYPE=''widechar'', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS)');
IF NOT EXISTS (SELECT 1 FROM dbo.Products)
    BULK INSERT dbo.Products   FROM '/tmp/csv16/07_Productos.csv'  WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
GO
