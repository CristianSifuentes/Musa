-- Datos iniciales de Clientes: los CSV de SQLDeep (D17) con sus mismos IDs. Solo carga una tabla si está VACÍA.
USE musa_clientes;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.TiposCliente)
    BULK INSERT dbo.TiposCliente FROM '/tmp/csv16/03_TiposCliente.csv' WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
IF NOT EXISTS (SELECT 1 FROM dbo.Clientes)
    BULK INSERT dbo.Clientes     FROM '/tmp/csv16/06_Clientes.csv'     WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
GO
