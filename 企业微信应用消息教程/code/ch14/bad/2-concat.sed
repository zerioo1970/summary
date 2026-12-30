# 改坏 2：SQL 用字符串拼接，不用参数（只用正常的部门名运行，不演示注入）
s/"SELECT UserId FROM dbo.Employee WHERE DeptName = @DeptName AND IsActive = 1 ORDER BY UserId", conn);/"SELECT UserId FROM dbo.Employee WHERE DeptName = N'" + deptName + "' AND IsActive = 1 ORDER BY UserId", conn);/
/cmd.Parameters.AddWithValue("@DeptName", deptName);/d
