# 改坏 1：日志文件夹用相对路径
s#string logDir = Path.Combine(AppContext.BaseDirectory, "logs");#string logDir = "logs";#
