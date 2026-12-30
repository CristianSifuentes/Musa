-- Initial Organization data: the SQLDeep CSVs (D17) with their same IDs (KEEPIDENTITY). Columns load by position.
-- Loads a table only when it is EMPTY: once the Organization service writes, this touches nothing.
-- The CSVs arrive converted to UTF-16 in /tmp/csv16 (contextos/cargar.sh).
-- Countries goes inside EXEC: SQL Server checks a BULK INSERT against the table when it compiles the batch, even if the IF skips
-- it, and 03_retiro.sql adds a column the CSV does not have (D28).
USE musa_organization;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Countries)
    EXEC (N'BULK INSERT dbo.Countries FROM ''/tmp/csv16/01_Paises.csv''     WITH (FORMAT=''CSV'', FIRSTROW=2, DATAFILETYPE=''widechar'', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS)');
IF NOT EXISTS (SELECT 1 FROM dbo.Branches)
    BULK INSERT dbo.Branches  FROM '/tmp/csv16/04_Sucursales.csv' WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
IF NOT EXISTS (SELECT 1 FROM dbo.Employees)
    BULK INSERT dbo.Employees FROM '/tmp/csv16/05_Empleados.csv'  WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
GO
