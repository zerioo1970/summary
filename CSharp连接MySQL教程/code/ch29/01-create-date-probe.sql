-- code/ch29/01-create-date-probe.sql
-- 管理员创建日期探针，并临时关闭当前会话的零日期检查来模拟老数据。
USE invoice_demo;
DROP TABLE IF EXISTS ch29_date_probe;
CREATE TABLE ch29_date_probe (
  probe_id       INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  date_value     DATE NOT NULL,
  datetime_value DATETIME NOT NULL,
  timestamp_value TIMESTAMP NOT NULL
);

SET time_zone = '+00:00';
INSERT INTO ch29_date_probe (date_value, datetime_value, timestamp_value)
VALUES ('2026-01-02', '2026-01-02 03:04:05', '2026-01-02 03:04:05');

SET @saved_sql_mode = @@SESSION.sql_mode;
SET SESSION sql_mode = REPLACE(REPLACE(@@SESSION.sql_mode,
  'NO_ZERO_DATE', ''), 'NO_ZERO_IN_DATE', '');
INSERT INTO ch29_date_probe (date_value, datetime_value, timestamp_value)
VALUES ('0000-00-00', '0000-00-00 00:00:00', '2026-01-02 03:04:05');
SET SESSION sql_mode = @saved_sql_mode;
