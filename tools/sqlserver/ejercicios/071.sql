-- Ejercicio 71 · respuesta oficial de SQLDeep (ejercicios/respuestas_tsql_musa.pdf, commit 9b6a525), copiada sin cambios
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
    VALUES (1, 30, 0, 12.99);
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;
    SELECT ERROR_NUMBER()   AS Numero,
           ERROR_SEVERITY() AS Severidad,
           ERROR_LINE()     AS Linea,
           ERROR_MESSAGE()  AS Mensaje;
END CATCH;
