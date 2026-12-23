// D:\wecom-login\WeComLogin\Program.cs（练习 1、2 参考答案）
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

// 开发时检查第 15–18 步"读成员、查部门"：不用 code，网址里直接写 userid
// 开发电脑的公网 IP 不在企业可信 IP 里时，这里会返回 60020（第 4 章 4.7 节）
app.MapGet("/api/dev/user/{userid}", async (string userid) =>
{
    var t = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}");
    if ((int)t!["errcode"]! != 0)
    {
        return Results.Json(new { ok = false, step = "gettoken", errcode = (int)t["errcode"]!, errmsg = (string?)t["errmsg"] }, statusCode: 500);
    }
    string token = (string)t["access_token"]!;

    var m = await http.GetFromJsonAsync<JsonNode>(
        $"{apiBase}/cgi-bin/user/get?access_token={token}&userid={Uri.EscapeDataString(userid)}");
    if ((int)m!["errcode"]! != 0)
    {
        return Results.Json(new { ok = false, step = "user/get", errcode = (int)m["errcode"]!, errmsg = (string?)m["errmsg"] }, statusCode: 500);
    }

    // 和 /api/me 一样逐个查部门名称；读不到的部门把 errcode 写进名称里，方便排查
    var names = new List<string>();
    foreach (var idNode in m["department"]!.AsArray())
    {
        int id = (int)idNode!;
        var d = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/department/get?access_token={token}&id={id}");
        int dErr = (int)d!["errcode"]!;
        names.Add(dErr == 0 ? (string)d["department"]!["name"]! : $"部门{id}（无法读取，errcode {dErr}）");
    }
    return Results.Ok(new { ok = true, userid, deptNames = string.Join("、", names) });
});

// 网页拿着企业微信给的 code 来问"我是谁"
// 流程：取 access_token → 用 code 换 userid → 查部门名称 → 按 userid 查 HRDB.dbo.Employee
app.MapGet("/api/me", async (string? code) =>
{
    if (string.IsNullOrEmpty(code))
    {
        return Results.Json(new { message = "缺少 code，请从企业微信里打开" }, statusCode: 400);
    }
    app.Logger.LogInformation("1/5 收到 code：{Code}", code);

    // 第 1 次调企业微信：取 access_token（和 /api/dev/token 一样）
    var t = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}");
    int errcode = (int)t!["errcode"]!;
    if (errcode != 0)
    {
        app.Logger.LogError("2/5 取 access_token 失败：{Errcode} {Errmsg}", errcode, (string?)t["errmsg"]);
        return Results.Json(new { message = "服务器取 access_token 失败", errcode }, statusCode: 500);
    }
    string token = (string)t["access_token"]!;
    app.Logger.LogInformation("2/5 取到 access_token");

    // 第 2 次调企业微信：用 code 换 userid
    // code 是从浏览器传来的，用 EscapeDataString 编码后再拼进网址，防止里面带 & 之类的字符
    var u = await http.GetFromJsonAsync<JsonNode>(
        $"{apiBase}/cgi-bin/auth/getuserinfo?access_token={token}&code={Uri.EscapeDataString(code)}");
    errcode = (int)u!["errcode"]!;
    if (errcode != 0)
    {
        // 最常见的是 40029：code 用过了（刷新页面）或者过期了
        app.Logger.LogWarning("3/5 code 换 userid 失败：{Errcode} {Errmsg}", errcode, (string?)u["errmsg"]);
        return Results.Json(new { message = "身份验证失败，请从企业微信重新打开", errcode }, statusCode: 401);
    }
    // 企业成员返回 userid；不是企业成员只返回 openid，没有 userid
    string? userid = (string?)u["userid"];
    if (userid == null)
    {
        app.Logger.LogWarning("3/5 不是企业成员，openid={Openid}", (string?)u["openid"]);
        return Results.Json(new { message = "你不是本企业成员，不能使用" }, statusCode: 403);
    }
    app.Logger.LogInformation("3/5 code 换出 userid：{UserId}", userid);

    // 第 3 次调企业微信：读成员，返回里的 department 是部门 ID 数组，例如 [3,4]
    var m = await http.GetFromJsonAsync<JsonNode>(
        $"{apiBase}/cgi-bin/user/get?access_token={token}&userid={Uri.EscapeDataString(userid)}");
    errcode = (int)m!["errcode"]!;
    if (errcode != 0)
    {
        app.Logger.LogError("4/5 读成员失败：{Errcode} {Errmsg}", errcode, (string?)m["errmsg"]);
        return Results.Json(new { message = "读取企业微信成员信息失败", errcode }, statusCode: 500);
    }

    // 每个部门 ID 调一次 department/get，取出部门名称
    var names = new List<string>();
    // 🟨 练习 1：记下主部门 ID，循环里遇到它就记下名称
    int mainId = (int)m["main_department"]!;
    string? mainDeptName = null;
    foreach (var idNode in m["department"]!.AsArray())
    {
        int id = (int)idNode!;
        var d = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/department/get?access_token={token}&id={id}");
        if ((int)d!["errcode"]! != 0)
        {
            // 某个部门读不到（例如不在应用可见范围内）时不让整个页面失败，显示部门编号
            app.Logger.LogWarning("4/5 部门 {Id} 读取失败：{Errcode} {Errmsg}", id, (int)d["errcode"]!, (string?)d["errmsg"]);
            names.Add($"部门{id}（无法读取）");
            continue;
        }
        string name = (string)d["department"]!["name"]!;
        if (id == mainId) mainDeptName = name;   // 🟨 练习 1

        // 🟨 练习 2：上级不是根部门（ID 1）时，再查一次上级，显示成"上级/本部门"
        int parentId = (int)d["department"]!["parentid"]!;
        if (parentId != 1)
        {
            var p = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/department/get?access_token={token}&id={parentId}");
            if ((int)p!["errcode"]! == 0)
            {
                name = (string)p["department"]!["name"]! + "/" + name;
            }
        }
        names.Add(name);
    }
    // 多个部门用顿号连起来
    string deptNames = string.Join("、", names);
    app.Logger.LogInformation("4/5 部门：{DeptNames}", deptNames);

    // 按 userid 查库：userid 就是 LoginName，查法和 /api/employees/{loginName} 一样
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE LoginName = @LoginName", conn);
    cmd.Parameters.Add("@LoginName", SqlDbType.VarChar, 64).Value = userid;
    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        app.Logger.LogWarning("5/5 员工表里没有：{UserId}", userid);
        return Results.Json(new { message = $"系统里没有你的员工资料（{userid}），请联系管理员" }, statusCode: 404);
    }
    app.Logger.LogInformation("5/5 查到员工：{UserId}", userid);

    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.IsDBNull(2) ? null : reader.GetString(2),
        deptNames,   // 来自企业微信通讯录，不在员工表里
        mainDeptName // 🟨 练习 1
    });
});

app.Run();
