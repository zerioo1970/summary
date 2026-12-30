// D:\wecom-login\WeComLogin\Program.cs（练习 2 参考答案）
using System.Data;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// 从 appsettings.json 的 "ConnectionStrings": { "HRDB": ... } 读连接串
// 末尾的 ! 表示"我确定配置里有它"；真没配时，下面 OpenAsync 会报错
string connStr = builder.Configuration.GetConnectionString("HRDB")!;

// 调企业微信用的配置，来自 "WeCom" 节
// ApiBase（接口地址）写在 appsettings.json 里；CorpId、Secret 是机密：
// 开发时放在"用户机密"里（不在项目文件夹中），上线时放在服务器上的 appsettings.Production.json
string apiBase = builder.Configuration["WeCom:ApiBase"]!;
string corpId = builder.Configuration["WeCom:CorpId"] ?? "";
string secret = builder.Configuration["WeCom:Secret"] ?? "";

// 机密没配置就不启动：启动时就报出原因，比运行到一半才看到 41002、41004 更容易发现
if (corpId == "" || secret == "")
{
    throw new InvalidOperationException(
        "没有配置 WeCom:CorpId 或 WeCom:Secret。开发时填在用户机密里，上线时填在 appsettings.Production.json 里");
}

// 整个网站只建一个 HttpClient，所有请求共用（每次 new 一个会耗尽连接）
// 超时设 10 秒：默认是 100 秒，企业微信连不上时页面会一直停在"正在识别身份…"
var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

// 访问 / 时改成找 wwwroot/index.html（只改路径，不发文件）
app.UseDefaultFiles();
// 把 wwwroot 里的文件原样发给浏览器
app.UseStaticFiles();

// {loginName} 是路由参数，会自动传给同名的 lambda 参数 loginName
app.MapGet("/api/employees/{loginName}", async (string loginName) =>
{
    // 写一行日志，运行时在 VS 的控制台窗口里能看到每次查的是谁
    app.Logger.LogInformation("查询员工：{LoginName}", loginName);

    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE LoginName = @LoginName", conn);
    // 用参数传值，不拼接字符串：地址栏里输入什么都只会被当成一个登录名
    cmd.Parameters.Add("@LoginName", SqlDbType.VarChar, 64).Value = loginName;

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        app.Logger.LogWarning("没有这个员工：{LoginName}", loginName);
        // 查不到返回 404，前端据此显示"没有这个员工"
        return Results.NotFound(new { message = $"找不到登录名为 {loginName} 的员工" });
    }

    // 匿名对象会被自动转成 JSON，属性名就是 JSON 的字段名
    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
    });
});

// 开发时检查"能不能取到 access_token"。第 7 章会改成只在开发环境开放
app.MapGet("/api/dev/token", async () =>
{
    var url = $"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}";
    // 发 GET 请求，把返回的 JSON 读成 JsonNode，不用为它定义类
    var json = await http.GetFromJsonAsync<JsonNode>(url);

    int errcode = (int)json!["errcode"]!;
    app.Logger.LogInformation("gettoken 返回 errcode={Errcode}", errcode);

    // 企业微信出错时 HTTP 也是 200，必须看 errcode
    if (errcode != 0)
    {
        return Results.Json(new { ok = false, errcode, errmsg = (string?)json["errmsg"] }, statusCode: 500);
    }

    string token = (string)json["access_token"]!;
    // 只返回开头几位，access_token 不能完整地交给浏览器
    return Results.Ok(new { ok = true, tokenStart = token[..12] + "...", expiresIn = (int)json["expires_in"]! });
});

// 🟨 练习 2：按部门 ID 查部门名称。先取 token，再调 department/get，每一步都看 errcode
app.MapGet("/api/dev/department/{id}", async (int id) =>
{
    var t = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}");
    if ((int)t!["errcode"]! != 0)
    {
        return Results.Json(new { ok = false, errcode = (int)t["errcode"]!, errmsg = (string?)t["errmsg"] }, statusCode: 500);
    }
    string token = (string)t["access_token"]!;

    var d = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/department/get?access_token={token}&id={id}");
    int errcode = (int)d!["errcode"]!;
    if (errcode != 0)
    {
        return Results.Json(new { ok = false, errcode, errmsg = (string?)d["errmsg"] }, statusCode: 500);
    }
    // department 是一个对象，名称在它下面的 name
    return Results.Ok(new { id, name = (string)d["department"]!["name"]! });
});

app.Run();
