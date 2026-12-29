-- Ejercicio 19 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT SucursalID, NombreSucursal, Ciudad
FROM Sucursales
WHERE PaisID <> 1
ORDER BY SucursalID;
