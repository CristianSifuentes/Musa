-- La foto inicial de las copias locales (D4, paso 6.1). La corre cargar.sh como sa, DESPUÉS de cargar todos los
-- contextos: es la única vez que algo lee la base de otro contexto, y es un operador, no un servicio. Desde ahí, las
-- copias las mantienen los eventos. Idempotente: solo agrega las filas que faltan; nunca pisa lo que un evento actualizó.
SET NOCOUNT ON;
INSERT INTO musa_sales.dbo.CustomersCopy (CustomerId, FirstName, LastName, Email, IsActive)
SELECT c.CustomerId, c.FirstName, c.LastName, c.Email, c.IsActive FROM musa_customers.dbo.Customers c
WHERE NOT EXISTS (SELECT 1 FROM musa_sales.dbo.CustomersCopy x WHERE x.CustomerId = c.CustomerId);
INSERT INTO musa_sales.dbo.BranchesCopy (BranchId, Name, IsActive)
SELECT b.BranchId, b.Name, b.IsActive FROM musa_organization.dbo.Branches b
WHERE NOT EXISTS (SELECT 1 FROM musa_sales.dbo.BranchesCopy x WHERE x.BranchId = b.BranchId);
INSERT INTO musa_sales.dbo.EmployeesCopy (EmployeeId, BranchId, FirstName, LastName, IsActive)
SELECT e.EmployeeId, e.BranchId, e.FirstName, e.LastName, e.IsActive FROM musa_organization.dbo.Employees e
WHERE NOT EXISTS (SELECT 1 FROM musa_sales.dbo.EmployeesCopy x WHERE x.EmployeeId = e.EmployeeId);
INSERT INTO musa_sales.dbo.ProductsCopy (ProductId, ProductCode, Name, Price, IsActive)
SELECT p.ProductId, p.ProductCode, p.Name, p.Price, p.IsActive FROM musa_catalog.dbo.Products p
WHERE NOT EXISTS (SELECT 1 FROM musa_sales.dbo.ProductsCopy x WHERE x.ProductId = p.ProductId);
INSERT INTO musa_customers.dbo.CountriesCopy (CountryId, CountryCode, Name, IsActive)
SELECT c.CountryId, c.CountryCode, c.Name, c.IsActive FROM musa_organization.dbo.Countries c
WHERE NOT EXISTS (SELECT 1 FROM musa_customers.dbo.CountriesCopy x WHERE x.CountryId = c.CountryId);
