-- Ejercicio 13 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT (SELECT COUNT(*) FROM Clientes)  AS Clientes,
       (SELECT COUNT(*) FROM Productos) AS Productos,
       (SELECT COUNT(*) FROM Pedidos)   AS Pedidos;
