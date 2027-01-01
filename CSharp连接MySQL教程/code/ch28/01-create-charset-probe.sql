-- code/ch28/01-create-charset-probe.sql
-- 仅供第 28 章实测；三列故意使用不同字符集。
USE invoice_demo;
DROP TABLE IF EXISTS ch28_charset_probe;
CREATE TABLE ch28_charset_probe (
  probe_id  INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  latin_text VARCHAR(40) CHARACTER SET latin1 NULL,
  mb3_text   VARCHAR(40) CHARACTER SET utf8mb3 NULL,
  mb4_text   VARCHAR(40) CHARACTER SET utf8mb4 NULL
) DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
