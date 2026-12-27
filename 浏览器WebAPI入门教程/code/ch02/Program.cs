// D:\webapi-study\WebApiStudy\Program.cs
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// 访问 /ch02/ 这样的文件夹地址时，自动改成找里面的 index.html
// 必须写在 UseStaticFiles 前面，否则不起作用
app.UseDefaultFiles();

// 把 wwwroot 文件夹里的文件原样发给浏览器
app.UseStaticFiles();

app.Run();
