-- Ejercicio 54 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT 'Cliente' AS Tipo, Nombre, Apellido, Email FROM Clientes
UNION ALL
SELECT 'Empleado', Nombre, Apellido, Email FROM Empleados
ORDER BY Apellido, Nombre;
SELECT
  (SELECT COUNT(*) FROM (SELECT Nombre, Apellido FROM Clientes UNION     SELECT Nombre, Apellido FROM 
Empleados) u) AS ConUnion,
  (SELECT COUNT(*) FROM (SELECT Nombre, Apellido FROM Clientes UNION ALL SELECT Nombre, Apellido FROM 
Empleados) u) AS ConUnionAll;
