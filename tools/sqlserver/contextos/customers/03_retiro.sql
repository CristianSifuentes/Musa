-- D28 (Musa Web, fase 1): a customer type is retired, never deleted. The column is OURS, not SQLDeep's, so it lives apart and runs
-- AFTER 02_datos.sql: that BULK INSERT needs the table with exactly the CSV columns. Existing rows start active.
-- Idempotent and NON-destructive.
USE musa_customers;
GO
IF COL_LENGTH(N'dbo.CustomerTypes', N'IsActive') IS NULL
    ALTER TABLE dbo.CustomerTypes ADD IsActive BIT NOT NULL CONSTRAINT DF_CustomerTypes_IsActive DEFAULT 1;
GO
