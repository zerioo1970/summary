-- code/appendix-e/setup-procedure.sql
USE invoice_demo;
DROP PROCEDURE IF EXISTS get_input_invoice_info;
DELIMITER $$
CREATE PROCEDURE get_input_invoice_info(
  IN p_submit_by VARCHAR(30),
  IN p_apply_status TINYINT,
  IN p_folder_name VARCHAR(50)
)
BEGIN
  SELECT invoice_id, invoice_no, invoice_date, amount, seller_name,
         folder_name, submit_by, apply_status
  FROM input_invoice
  WHERE submit_by = p_submit_by
    AND apply_status = p_apply_status
    AND (p_folder_name IS NULL OR folder_name = p_folder_name)
  ORDER BY invoice_date DESC, invoice_id DESC;
END$$
DELIMITER ;
GRANT EXECUTE ON PROCEDURE invoice_demo.get_input_invoice_info
  TO 'app_invoice'@'%';
