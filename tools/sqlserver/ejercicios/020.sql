-- Ejercicio 20 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT Nombre, Apellido, FechaIngreso,
       DATEDIFF(YEAR, FechaIngreso, '2024-12-31') AS Anios
FROM Empleados
WHERE FechaIngreso < '2021-01-01'
ORDER BY FechaIngreso;
