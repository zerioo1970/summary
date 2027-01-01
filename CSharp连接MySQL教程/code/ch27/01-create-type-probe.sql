-- code/ch27/01-create-type-probe.sql
-- 仅供第 27 章实测；管理员创建，章末删除。
USE invoice_demo;
DROP TABLE IF EXISTS ch27_type_probe;
CREATE TABLE ch27_type_probe (
  probe_id       INT NOT NULL PRIMARY KEY,
  tiny_signed    TINYINT NOT NULL,
  tiny_unsigned  TINYINT UNSIGNED NOT NULL,
  small_signed   SMALLINT NOT NULL,
  small_unsigned SMALLINT UNSIGNED NOT NULL,
  medium_signed  MEDIUMINT NOT NULL,
  medium_unsigned MEDIUMINT UNSIGNED NOT NULL,
  int_value      INT NOT NULL,
  uint_value     INT UNSIGNED NOT NULL,
  big_value      BIGINT NOT NULL,
  ubig_value     BIGINT UNSIGNED NOT NULL,
  tiny_flag      TINYINT(1) NOT NULL,
  money_value    DECIMAL(12,2) NOT NULL,
  approx_value   DOUBLE NOT NULL,
  varchar_value  VARCHAR(20) NOT NULL,
  text_value     TEXT NOT NULL,
  char_value     CHAR(4) NOT NULL,
  blob_value     BLOB NOT NULL
);
INSERT INTO ch27_type_probe VALUES
  (1, -12, 250, -1234, 60000, -123456, 16000000,
   -2000000000, 4000000000, -9000000000000000000,
   18000000000000000000, 2, 12345.67, 0.1,
   '中文ABC', '一段文本', 'AB', X'00FF41');
