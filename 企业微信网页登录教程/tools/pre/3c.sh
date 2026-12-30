sed -i 's/^app.UseStaticFiles();$/app.UseStaticFiles();\napp.MapGet("\/", () => "WeComLogin 正在运行");/' Program.cs
