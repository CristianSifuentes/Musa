-- Datos iniciales de Catálogo: los CSV de SQLDeep (D17) con sus mismos IDs. Solo carga una tabla si está VACÍA.
USE musa_catalogo;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Categorias)
    BULK INSERT dbo.Categorias FROM '/tmp/csv16/02_Categorias.csv' WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos)
    BULK INSERT dbo.Productos  FROM '/tmp/csv16/07_Productos.csv'  WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
GO
