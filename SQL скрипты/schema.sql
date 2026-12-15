-- Создание БД и схемы для АРМ инженера по управлению
IF DB_ID('AerodromeConfigDB') IS NULL
CREATE DATABASE AerodromeConfigDB;
GO
USE AerodromeConfigDB;
GO

-- 1. Справочник типов оборудования
CREATE TABLE equipment_type (
type_id INT IDENTITY(1,1) NOT NULL,
type_name NVARCHAR(100) NOT NULL,
description NVARCHAR(500) NULL,
CONSTRAINT pk_equipment_type PRIMARY KEY (type_id),
CONSTRAINT uq_equipment_type_name UNIQUE (type_name)
);
GO

-- 2. Справочник местоположений
CREATE TABLE location (
location_id INT IDENTITY(1,1) NOT NULL,
location_name NVARCHAR(100) NOT NULL,
location_type NVARCHAR(50) NOT NULL,
notes NVARCHAR(500) NULL,
CONSTRAINT pk_location PRIMARY KEY (location_id),
CONSTRAINT uq_location_name UNIQUE (location_name),
CONSTRAINT ck_location_type CHECK (location_type IN ('подстанция','трасса','мачта'))
);
GO

-- 3. Справочник сотрудников
CREATE TABLE employee (
employee_id INT IDENTITY(1,1) NOT NULL,
full_name NVARCHAR(150) NOT NULL,
position NVARCHAR(100) NOT NULL,
department NVARCHAR(100) NOT NULL,
CONSTRAINT pk_employee PRIMARY KEY (employee_id)
);
GO

-- 4. Конфигурационные единицы
CREATE TABLE config_item (
ci_id INT IDENTITY(1,1) NOT NULL,
serial_number NVARCHAR(50) NOT NULL,
type_id INT NOT NULL,
location_id INT NOT NULL,
model NVARCHAR(100) NOT NULL,
manufacture_date DATE NULL,
commission_date DATE NOT NULL,
status  NVARCHAR(30) NOT NULL CONSTRAINT df_ci_status DEFAULT 'в эксплуатации',
responsible_employee_id INT NOT NULL,
CONSTRAINT pk_config_item PRIMARY KEY (ci_id),
CONSTRAINT uq_ci_serial UNIQUE (serial_number),
CONSTRAINT fk_ci_type FOREIGN KEY (type_id) REFERENCES equipment_type(type_id),
CONSTRAINT fk_ci_location FOREIGN KEY (location_id) REFERENCES location(location_id),
CONSTRAINT fk_ci_employee FOREIGN KEY (responsible_employee_id) REFERENCES employee(employee_id),
CONSTRAINT ck_ci_status CHECK (status IN ('в эксплуатации','на ремонте','списано'))
);
GO

-- 5. Заявки на изменение
CREATE TABLE change_request (
change_id INT IDENTITY(1,1) NOT NULL,
ci_id INT NOT NULL,
request_date DATE NOT NULL,
reason NVARCHAR(50) NOT NULL,
status NVARCHAR(30) NOT NULL CONSTRAINT df_cr_status DEFAULT 'черновик',
initiated_by_employee_id INT NOT NULL,
approved_by_employee_id INT NULL,
completion_date DATE NULL,
CONSTRAINT pk_change_request PRIMARY KEY (change_id),
CONSTRAINT fk_cr_ci FOREIGN KEY (ci_id) REFERENCES config_item(ci_id),
CONSTRAINT fk_cr_initiator FOREIGN KEY (initiated_by_employee_id) REFERENCES employee(employee_id),
CONSTRAINT fk_cr_approver FOREIGN KEY (approved_by_employee_id) REFERENCES employee(employee_id),
CONSTRAINT ck_cr_reason CHECK (reason IN ('замена','модернизация','ремонт')),
CONSTRAINT ck_cr_status CHECK (status IN ('черновик','на согласовании','одобрено','выполнено','отклонено')),
CONSTRAINT ck_cr_dates CHECK (completion_date IS NULL OR completion_date >= request_date)
);
GO

-- 6. Базовые конфигурации
CREATE TABLE config_baseline (
baseline_id INT IDENTITY(1,1) NOT NULL,
ci_id INT NOT NULL,
baseline_date DATE NOT NULL,
description NVARCHAR(500) NOT NULL,
approved_by_employee_id INT NOT NULL,
change_id INT NULL,
CONSTRAINT pk_config_baseline PRIMARY KEY (baseline_id),
CONSTRAINT fk_bl_ci FOREIGN KEY (ci_id) REFERENCES config_item(ci_id),
CONSTRAINT fk_bl_approver FOREIGN KEY (approved_by_employee_id) REFERENCES employee(employee_id),
CONSTRAINT fk_bl_change FOREIGN KEY (change_id) REFERENCES change_request(change_id)
);
GO

-- 7. Связи между CI
CREATE TABLE ci_connection (
connection_id INT IDENTITY(1,1) NOT NULL,
source_ci_id INT NOT NULL,
target_ci_id INT NOT NULL,
connection_type NVARCHAR(50) NOT NULL,
notes NVARCHAR(300) NULL,
CONSTRAINT pk_ci_connection PRIMARY KEY (connection_id),
CONSTRAINT fk_conn_source FOREIGN KEY (source_ci_id) REFERENCES config_item(ci_id),
CONSTRAINT fk_conn_target FOREIGN KEY (target_ci_id) REFERENCES config_item(ci_id),
CONSTRAINT uq_conn UNIQUE (source_ci_id, target_ci_id, connection_type),
CONSTRAINT ck_conn_self CHECK (source_ci_id <> target_ci_id),
CONSTRAINT ck_conn_type CHECK (connection_type IN ('питает','управляет','резервирует'))
);
GO

-- 8. История статусов CI
CREATE TABLE ci_status_history (
history_id INT IDENTITY(1,1) NOT NULL,
ci_id INT NOT NULL,
old_status NVARCHAR(30) NOT NULL,
new_status NVARCHAR(30) NOT NULL,
change_date DATETIME2 NOT NULL CONSTRAINT df_hist_date DEFAULT SYSDATETIME(),
change_id INT NULL,
changed_by_employee_id INT NOT NULL,
CONSTRAINT pk_ci_status_history PRIMARY KEY (history_id),
CONSTRAINT fk_hist_ci FOREIGN KEY (ci_id) REFERENCES config_item(ci_id),
CONSTRAINT fk_hist_change FOREIGN KEY (change_id) REFERENCES change_request(change_id),
CONSTRAINT fk_hist_employee FOREIGN KEY (changed_by_employee_id) REFERENCES employee(employee_id)
);
GO

-- 9. Записи об отказах и ТО
CREATE TABLE maintenance_record (
record_id INT IDENTITY(1,1) NOT NULL,
ci_id INT NOT NULL,
event_date DATE NOT NULL,
event_type NVARCHAR(30) NOT NULL,
description NVARCHAR(500) NOT NULL,
resolved_date DATE NULL,
related_change_id INT NULL,
CONSTRAINT pk_maintenance_record PRIMARY KEY (record_id),
CONSTRAINT fk_mr_ci FOREIGN KEY (ci_id) REFERENCES config_item(ci_id),
CONSTRAINT fk_mr_change FOREIGN KEY (related_change_id) REFERENCES change_request(change_id),
CONSTRAINT ck_mr_type CHECK (event_type IN ('отказ','плановое ТО','внеплановый ремонт')),
CONSTRAINT ck_mr_dates CHECK (resolved_date IS NULL OR resolved_date >= event_date)
);
GO

-- Индекс для запроса поиска CI по типу и статусу
-- Частый запрос ФТ-02 фильтрует по type_id и status
CREATE NONCLUSTERED INDEX ix_ci_type_status ON config_item (type_id, status)
INCLUDE (serial_number, model, location_id, responsible_employee_id);
GO

-- VIEW для повторно используемой выборки
-- Карточка CI с названиями типа, места и ответственного
CREATE VIEW vw_config_item_full AS
SELECT
ci.ci_id,
ci.serial_number,
et.type_name,
l.location_name,
ci.model,
ci.commission_date,
ci.status,
e.full_name AS responsible_employee
FROM config_item ci
JOIN equipment_type et ON et.type_id = ci.type_id
JOIN location l ON l.location_id = ci.location_id
JOIN employee e ON e.employee_id = ci.responsible_employee_id;
GO