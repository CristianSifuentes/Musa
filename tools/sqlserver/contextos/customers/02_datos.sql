-- Initial Customers data: the SQLDeep CSVs (D17) with their same IDs. Loads a table only when it is EMPTY.
-- CustomerTypes goes inside EXEC because 03_retiro.sql adds a column the CSV does not have (see organization/02_datos.sql).
USE musa_customers;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.CustomerTypes)
    EXEC (N'BULK INSERT dbo.CustomerTypes FROM ''/tmp/csv16/03_TiposCliente.csv'' WITH (FORMAT=''CSV'', FIRSTROW=2, DATAFILETYPE=''widechar'', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS)');
IF NOT EXISTS (SELECT 1 FROM dbo.Customers)
    BULK INSERT dbo.Customers     FROM '/tmp/csv16/06_Clientes.csv'     WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
GO
