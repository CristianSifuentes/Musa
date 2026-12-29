-- Ejercicio 36 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT DISTINCT c.ClienteID, c.Nombre, c.Apellido,
       ps.NombrePais AS PaisSucursal, s.NombreSucursal
FROM Clientes c
JOIN Paises     pc ON pc.PaisID     = c.PaisID
JOIN Pedidos    p  ON p.ClienteID   = c.ClienteID
JOIN Sucursales s  ON s.SucursalID  = p.SucursalID
JOIN Paises     ps ON ps.PaisID     = s.PaisID
WHERE pc.NombrePais = 'Chile'
  AND s.PaisID <> c.PaisID
ORDER BY c.ClienteID;
