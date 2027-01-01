-- D57 (CQRS in the catalog): every change to a product gets a bigger RowVersion, set by SQL Server itself, so no code path can
-- forget it. Catalog.Api.Read applies a product only if its version is newer. The column is OURS, not SQLDeep's: it runs AFTER
-- 02_datos.sql, whose BULK INSERT needs exactly the CSV columns. Idempotent and NON-destructive.
USE musa_catalog;
GO
IF COL_LENGTH(N'dbo.Products', N'RowVersion') IS NULL
    ALTER TABLE dbo.Products ADD RowVersion ROWVERSION NOT NULL;
GO
-- How far Catalog.Api.Write has already announced its products to the read side: one row. 0 = announce everything again.
IF OBJECT_ID(N'dbo.ReadModelCursor', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReadModelCursor (
        Id          TINYINT NOT NULL CONSTRAINT PK_ReadModelCursor PRIMARY KEY CONSTRAINT CK_ReadModelCursor_One CHECK (Id = 1),
        LastVersion BIGINT  NOT NULL
    );
    INSERT dbo.ReadModelCursor (Id, LastVersion) VALUES (1, 0);
END
GO
