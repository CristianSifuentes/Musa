-- Datos iniciales de Organización: los CSV de SQLDeep (D17) con sus mismos IDs (KEEPIDENTITY).
-- Solo carga una tabla si está VACÍA: cuando el servicio de Organización escriba, esto ya no toca nada.
-- Los CSV llegan convertidos a UTF-16 en /tmp/csv16 (contextos/cargar.sh).
USE musa_organizacion;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Paises)
    BULK INSERT dbo.Paises     FROM '/tmp/csv16/01_Paises.csv'     WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
IF NOT EXISTS (SELECT 1 FROM dbo.Sucursales)
    BULK INSERT dbo.Sucursales FROM '/tmp/csv16/04_Sucursales.csv' WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
IF NOT EXISTS (SELECT 1 FROM dbo.Empleados)
    BULK INSERT dbo.Empleados  FROM '/tmp/csv16/05_Empleados.csv'  WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK, CHECK_CONSTRAINTS);
GO
