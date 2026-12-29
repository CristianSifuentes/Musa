-- Ejercicio 15 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT ClienteID,
       CONCAT(Nombre, ' ', Apellido) AS NombreCompleto,
       Email
FROM Clientes
ORDER BY ClienteID;
