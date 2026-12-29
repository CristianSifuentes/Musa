-- Ejercicio 14 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT MIN(Precio)                       AS PrecioMinimo,
       MAX(Precio)                       AS PrecioMaximo,
       CAST(AVG(Precio) AS DECIMAL(10,2)) AS PrecioPromedio
FROM Productos;
