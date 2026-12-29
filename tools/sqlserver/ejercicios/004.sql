-- Ejercicio 4 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT Nombre, Apellido, FechaRegistro
FROM Clientes
WHERE FechaRegistro >= '2024-01-01'
  AND FechaRegistro <  '2025-01-01'
ORDER BY FechaRegistro;
