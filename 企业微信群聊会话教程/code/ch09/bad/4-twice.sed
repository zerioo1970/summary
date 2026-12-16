s/^int rows = cmd.ExecuteNonQuery();/cmd.ExecuteNonQuery();\nint rows = cmd.ExecuteNonQuery();   \/\/ 改坏：同一条 INSERT 执行两次/
