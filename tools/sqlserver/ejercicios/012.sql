-- Ejercicio 12 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT COUNT(*)              AS TotalPedidos,
       COUNT(Notas)          AS ConNotas,
       COUNT(*) - COUNT(Notas) AS SinNotas
FROM Pedidos;
