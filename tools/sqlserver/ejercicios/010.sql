-- Ejercicio 10 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT Nombre, Apellido, Cargo
FROM Empleados
WHERE Cargo IN ('Vendedor Senior', 'Vendedor Junior')
ORDER BY Cargo, Apellido;
