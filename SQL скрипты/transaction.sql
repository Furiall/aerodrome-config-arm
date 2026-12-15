BEGIN TRY
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM change_request WHERE change_id = 11 AND status = 'одобрено')
THROW 50001, 'Недопустимый переход статуса', 1;
UPDATE change_request SET status = 'выполнено', completion_date = '2024-11-25' WHERE change_id = 11;
INSERT INTO config_baseline (ci_id, baseline_date, description, approved_by_employee_id, change_id)
SELECT ci_id, '2024-11-25', 'Завершение заявки №11', approved_by_employee_id, change_id FROM change_request WHERE change_id = 11;
INSERT INTO ci_status_history (ci_id, old_status, new_status, change_date, change_id, changed_by_employee_id)
SELECT ci_id, 'на ремонте', 'в эксплуатации', SYSDATETIME(), change_id, initiated_by_employee_id FROM change_request WHERE change_id = 11;
COMMIT TRANSACTION;
PRINT 'COMMIT OK';
END TRY
BEGIN CATCH
ROLLBACK TRANSACTION;
PRINT 'ROLLBACK: ' + ERROR_MESSAGE();
THROW;
END CATCH;