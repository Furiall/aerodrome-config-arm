-- Q01. Поиск оборудования по типу и статусу
SELECT ci.ci_id, ci.serial_number, et.type_name, l.location_name,
       ci.model, ci.commission_date, ci.status
FROM config_item ci
JOIN equipment_type et ON et.type_id = ci.type_id
JOIN location l ON l.location_id = ci.location_id
WHERE ci.type_id = @type_id AND ci.status = @status
ORDER BY ci.commission_date DESC;

-- Q02. Поиск по серийному номеру или местоположению
SELECT ci.ci_id, ci.serial_number, et.type_name, l.location_name, ci.status
FROM config_item ci
JOIN equipment_type et ON et.type_id = ci.type_id
JOIN location l ON l.location_id = ci.location_id
WHERE ci.serial_number LIKE '%' + @search + '%'
   OR l.location_name LIKE '%' + @search + '%'
ORDER BY ci.serial_number;

-- Q03. Карточка оборудования
SELECT ci.ci_id, ci.serial_number, et.type_name, l.location_name,
       ci.model, ci.manufacture_date, ci.commission_date,
       ci.status, e.full_name AS responsible
FROM config_item ci
JOIN equipment_type et ON et.type_id = ci.type_id
JOIN location l ON l.location_id = ci.location_id
JOIN employee e ON e.employee_id = ci.responsible_employee_id
WHERE ci.ci_id = @ci_id;

-- Q04. Заявки с инициатором, согласующим и оборудованием
SELECT cr.change_id, ci.serial_number, cr.request_date, cr.reason, cr.status,
       ei.full_name AS initiator,
       ea.full_name AS approver,
       cr.completion_date
FROM change_request cr
JOIN config_item ci ON ci.ci_id = cr.ci_id
JOIN employee ei ON ei.employee_id = cr.initiated_by_employee_id
LEFT JOIN employee ea ON ea.employee_id = cr.approved_by_employee_id
WHERE cr.status = @status
ORDER BY cr.request_date;

-- Q05. Связи между оборудованием
SELECT cc.connection_id,
       src.serial_number AS source_ci, st.type_name AS source_type,
       tgt.serial_number AS target_ci, tt.type_name AS target_type,
       cc.connection_type
FROM ci_connection cc
JOIN config_item src ON src.ci_id = cc.source_ci_id
JOIN config_item tgt ON tgt.ci_id = cc.target_ci_id
JOIN equipment_type st ON st.type_id = src.type_id
JOIN equipment_type tt ON tt.type_id = tgt.type_id
ORDER BY src.serial_number, tgt.serial_number;

-- Q06. Количество оборудования по типам и статусам
SELECT et.type_name, ci.status, COUNT(*) AS cnt
FROM config_item ci
JOIN equipment_type et ON et.type_id = ci.type_id
GROUP BY et.type_name, ci.status
ORDER BY et.type_name, ci.status;

-- Q07. Активные инициаторы (с HAVING)
SELECT e.full_name, COUNT(*) AS request_count
FROM change_request cr
JOIN employee e ON e.employee_id = cr.initiated_by_employee_id
GROUP BY e.full_name
HAVING COUNT(*) > @min_count
ORDER BY request_count DESC;

-- Q08. Последний статус оборудования (CTE)
WITH last_history AS (
    SELECT ci_id, new_status, change_date,
           ROW_NUMBER() OVER (PARTITION BY ci_id ORDER BY change_date DESC) AS rn
    FROM ci_status_history
)
SELECT ci.ci_id, ci.serial_number, lh.new_status, lh.change_date
FROM config_item ci
JOIN last_history lh ON lh.ci_id = ci.ci_id AND lh.rn = 1
ORDER BY ci.ci_id;

-- Q09. Оборудование без исходящих связей (NOT EXISTS)
SELECT ci.ci_id, ci.serial_number, et.type_name
FROM config_item ci
JOIN equipment_type et ON et.type_id = ci.type_id
WHERE NOT EXISTS (
    SELECT 1 FROM ci_connection cc WHERE cc.source_ci_id = ci.ci_id
)
ORDER BY ci.serial_number;

-- Q10. Добавление оборудования (INSERT)
INSERT INTO config_item (serial_number, type_id, location_id, model, commission_date, responsible_employee_id)
VALUES (@serial, @type_id, @location_id, @model, @commission_date, @employee_id);

-- Q11. Изменение паспортных данных оборудования (UPDATE)
UPDATE config_item
SET serial_number = @serial,
    type_id = @type_id,
    location_id = @location_id,
    model = @model,
    commission_date = @commission_date,
    responsible_employee_id = @employee_id
WHERE ci_id = @ci_id;

-- Q12. Удаление черновика заявки (DELETE)
DELETE FROM change_request
WHERE change_id = @change_id AND status = N'черновик';