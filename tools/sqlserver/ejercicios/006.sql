-- Ejercicio 6 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT ClienteID, Nombre, Apellido
FROM Clientes
WHERE Apellido LIKE 'R%'
ORDER BY Apellido, Nombre;
