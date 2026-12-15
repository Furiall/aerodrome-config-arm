USE AerodromeConfigTestDB;
GO

DECLARE @passed INT = 0;
DECLARE @failed INT = 0;

-- Т-01: уникальность серийного номера
BEGIN TRY
    INSERT INTO config_item (serial_number, type_id, location_id, model, commission_date, responsible_employee_id)
    VALUES ('CCR-001', 1, 1, 'TEST', '2024-01-01', 1);
    PRINT 'Т-01: ПРОВАЛ (дубликат вставлен)';
    SET @failed = @failed + 1;
END TRY
BEGIN CATCH
    IF ERROR_MESSAGE() LIKE '%uq_ci_serial%'
    BEGIN
        PRINT 'Т-01: ПРОЙДЕН';
        SET @passed = @passed + 1;
    END
    ELSE
    BEGIN
        PRINT 'Т-01: ПРОВАЛ (' + ERROR_MESSAGE() + ')';
        SET @failed = @failed + 1;
    END
END CATCH;

-- Т-02: запрет самосвязи
BEGIN TRY
    INSERT INTO ci_connection (source_ci_id, target_ci_id, connection_type)
    VALUES (1, 1, 'питает');
    PRINT 'Т-02: ПРОВАЛ (самосвязь вставлена)';
    SET @failed = @failed + 1;
END TRY
BEGIN CATCH
    IF ERROR_MESSAGE() LIKE '%ck_conn_self%'
    BEGIN
        PRINT 'Т-02: ПРОЙДЕН';
        SET @passed = @passed + 1;
    END
    ELSE
    BEGIN
        PRINT 'Т-02: ПРОВАЛ (' + ERROR_MESSAGE() + ')';
        SET @failed = @failed + 1;
    END
END CATCH;

-- Т-03: дата завершения не раньше даты создания
BEGIN TRY
    UPDATE change_request SET completion_date = '2024-01-01' WHERE change_id = 1;
    PRINT 'Т-03: ПРОВАЛ (дата обновлена)';
    SET @failed = @failed + 1;
END TRY
BEGIN CATCH
    IF ERROR_MESSAGE() LIKE '%ck_cr_dates%'
    BEGIN
        PRINT 'Т-03: ПРОЙДЕН';
        SET @passed = @passed + 1;
    END
    ELSE
    BEGIN
        PRINT 'Т-03: ПРОВАЛ (' + ERROR_MESSAGE() + ')';
        SET @failed = @failed + 1;
    END
END CATCH;

-- Т-06: запрет удаления оборудования со связями
BEGIN TRY
    DELETE FROM config_item WHERE ci_id = 1;
    PRINT 'Т-06: ПРОВАЛ (удаление прошло)';
    SET @failed = @failed + 1;
END TRY
BEGIN CATCH
    IF ERROR_MESSAGE() LIKE '%REFERENCE%' OR ERROR_MESSAGE() LIKE '%fk_%'
    BEGIN
        PRINT 'Т-06: ПРОЙДЕН';
        SET @passed = @passed + 1;
    END
    ELSE
    BEGIN
        PRINT 'Т-06: ПРОВАЛ (' + ERROR_MESSAGE() + ')';
        SET @failed = @failed + 1;
    END
END CATCH;

-- Т-08: недопустимый статус
BEGIN TRY
    UPDATE config_item SET status = 'неизвестно' WHERE ci_id = 1;
    PRINT 'Т-08: ПРОВАЛ (статус обновлён)';
    SET @failed = @failed + 1;
END TRY
BEGIN CATCH
    IF ERROR_MESSAGE() LIKE '%ck_ci_status%'
    BEGIN
        PRINT 'Т-08: ПРОЙДЕН';
        SET @passed = @passed + 1;
    END
    ELSE
    BEGIN
        PRINT 'Т-08: ПРОВАЛ (' + ERROR_MESSAGE() + ')';
        SET @failed = @failed + 1;
    END
END CATCH;

-- Итог
PRINT '';
PRINT 'ИТОГ: Пройдено ' + CAST(@passed AS VARCHAR) + ', провалено ' + CAST(@failed AS VARCHAR);
GO