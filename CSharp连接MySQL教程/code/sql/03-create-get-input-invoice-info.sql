-- code/sql/03-create-get-input-invoice-info.sql
-- 创建查询发票的存储过程。先执行 01 和 02；本脚本可重复执行。
USE invoice_demo;

DROP PROCEDURE IF EXISTS get_input_invoice_info;

DELIMITER $$
CREATE PROCEDURE get_input_invoice_info(
    IN p_submit_by VARCHAR(30),
    IN p_apply_status TINYINT,
    IN p_folder_name VARCHAR(50)
)
SQL SECURITY DEFINER
BEGIN
    SELECT invoice_id, invoice_no, invoice_date, amount, seller_name,
           folder_name, submit_by, apply_status, remark, created_at
    FROM input_invoice
    WHERE submit_by = p_submit_by
      AND apply_status = p_apply_status
      AND (p_folder_name IS NULL OR folder_name = p_folder_name)
    ORDER BY invoice_date DESC, invoice_id DESC;
END$$
DELIMITER ;

-- 02-create-app-user.sql 已建好账号；GRANT 不会代替 CREATE USER。
GRANT EXECUTE ON PROCEDURE invoice_demo.get_input_invoice_info
TO 'app_invoice'@'%';

SHOW CREATE PROCEDURE get_input_invoice_info;
