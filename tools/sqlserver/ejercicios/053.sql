-- Ejercicio 53 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
WITH Perdidos AS (
    SELECT ClienteID FROM Pedidos
    WHERE FechaPedido >= '2023-01-01' AND FechaPedido < '2024-01-01'
    EXCEPT
    SELECT ClienteID FROM Pedidos
    WHERE FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01'
)
SELECT c.ClienteID, c.Nombre, c.Apellido
FROM Perdidos x
JOIN Clientes c ON c.ClienteID = x.ClienteID
ORDER BY c.ClienteID;
