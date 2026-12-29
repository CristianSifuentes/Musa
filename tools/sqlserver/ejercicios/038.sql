-- Ejercicio 38 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
SELECT t.NombreTipo,
       COUNT(*) AS Pedidos,
       CAST(AVG(p.Total) AS DECIMAL(12,2)) AS TicketPromedio
FROM Pedidos p
JOIN Clientes     c ON c.ClienteID     = p.ClienteID
JOIN TiposCliente t ON t.TipoClienteID = c.TipoClienteID
WHERE p.Estado = 'Completado'
GROUP BY t.NombreTipo
ORDER BY TicketPromedio DESC;
