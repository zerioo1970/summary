// D:\wecom-login\WeComMock\Program.cs
// 模拟企业微信：只在你的电脑上用，按官方文档的格式返回结果，不连真实的企业微信
using System.Collections.Concurrent;
using System.Net;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// ===== 模拟的企业数据（相当于企业微信管理后台里看到的东西） =====
const string CorpId = "wwmock0000000001";        // 企业ID
const string Secret = "mock-secret-1000002";     // 应用 Secret
const string TrustedDomain = "localhost:5080";   // 应用的可信域名

// 部门：ID → (名称, 上级部门ID)
var departments = new Dictionary<int, (string Name, int ParentId)>
{
    [1] = ("示例公司", 0),
    [2] = ("销售部", 1),
    [3] = ("华东区", 2),
    [4] = ("技术部", 1),
};
// 成员：userid → (姓名, 所在部门)。孙七在企业微信里有，在 HRDB.dbo.Employee 里没有
var members = new Dictionary<string, (string Name, int[] Departments)>
{
    ["zhangsan"] = ("张三", [2]),
    ["lisi"] = ("李四", [3, 4]),
    ["wangwu"] = ("王五", [4]),
    ["sunqi"] = ("孙七", [2]),
};

// 发出去的 access_token（→ 发出时间）和 code（→ 是谁、跳回哪个域名、发出时间）
var tokens = new ConcurrentDictionary<string, DateTime>();
var codes = new ConcurrentDictionary<string, (string Who, string Host, DateTime Time)>();

// 企业微信的业务错误也是 HTTP 200，只是 errcode 不为 0
IResult Error(int errcode, string errmsg) => Results.Json(new { errcode, errmsg });
bool TokenOk(string? t) =>
    t != null && tokens.TryGetValue(t, out var time) && DateTime.Now - time < TimeSpan.FromSeconds(7200);

// ===== ① 授权页（真实地址 https://open.weixin.qq.com/connect/oauth2/authorize） =====
// 真实企业微信在这里认出手机上登录的员工；模拟时让你点选"假装是谁"
app.MapGet("/connect/oauth2/authorize", (string? appid, string? redirect_uri, string? state) =>
{
    if (appid != CorpId || string.IsNullOrEmpty(redirect_uri))
    {
        return Results.Content($"<p>参数错误：appid 应为 {CorpId}，redirect_uri 不能为空</p>", "text/html; charset=utf-8");
    }

    var links = "";
    foreach (var (userid, m) in members)
    {
        links += $"<li><a href=\"/mock/pick?who={userid}&redirect_uri={WebUtility.UrlEncode(redirect_uri)}&state={WebUtility.UrlEncode(state)}\">{m.Name}（{userid}）</a></li>";
    }
    links += $"<li><a href=\"/mock/pick?who=external&redirect_uri={WebUtility.UrlEncode(redirect_uri)}&state={WebUtility.UrlEncode(state)}\">公司外部人员（不是企业成员）</a></li>";

    var html = $$"""
        <!doctype html><html lang="zh-CN"><head><meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1"><title>模拟企业微信授权</title>
        <style>body{font-family:sans-serif;margin:24px;font-size:18px} li{margin:12px 0}</style></head>
        <body><h2>模拟企业微信授权页</h2>
        <p>真实企业微信会自动认出手机上登录的员工。这里请点选你要假装的人：</p>
        <ul>{{links}}</ul>
        <p style="color:#888;font-size:14px">完成后跳回：{{WebUtility.HtmlEncode(redirect_uri)}}</p></body></html>
        """;
    return Results.Content(html, "text/html; charset=utf-8");
});

// ② 点选以后：生成 code，记下对应关系，302 跳回 redirect_uri?code=...&state=...
app.MapGet("/mock/pick", (string who, string redirect_uri, string? state) =>
{
    var code = "MOCKCODE" + Guid.NewGuid().ToString("N");
    codes[code] = (who, new Uri(redirect_uri).Authority, DateTime.Now);
    app.Logger.LogInformation("发出 code：{Code}，对应 {Who}", code, who);

    var sep = redirect_uri.Contains('?') ? "&" : "?";
    return Results.Redirect($"{redirect_uri}{sep}code={code}&state={WebUtility.UrlEncode(state)}");
});

// ===== ③ gettoken（真实地址 https://qyapi.weixin.qq.com/cgi-bin/gettoken） =====
app.MapGet("/cgi-bin/gettoken", (string? corpid, string? corpsecret) =>
{
    if (string.IsNullOrEmpty(corpid)) return Error(41002, "corpid missing");
    if (string.IsNullOrEmpty(corpsecret)) return Error(41004, "corpsecret missing");
    if (corpid != CorpId) return Error(40013, "invalid corpid");
    if (corpsecret != Secret) return Error(40001, "invalid credential");

    var token = "MOCKTOKEN" + Guid.NewGuid().ToString("N");
    tokens[token] = DateTime.Now;
    app.Logger.LogInformation("发出 access_token：{Token}", token);
    return Results.Json(new { errcode = 0, errmsg = "ok", access_token = token, expires_in = 7200 });
});

// ===== ④ 用 code 换 userid（真实地址 .../cgi-bin/auth/getuserinfo） =====
app.MapGet("/cgi-bin/auth/getuserinfo", (string? access_token, string? code) =>
{
    if (!TokenOk(access_token)) return Error(40014, "invalid access_token");
    // TryRemove：取出的同时删掉，所以同一个 code 第二次来就找不到了（只能用一次）
    if (code == null || !codes.TryRemove(code, out var c)) return Error(40029, "invalid code");
    if (DateTime.Now - c.Time > TimeSpan.FromMinutes(5)) return Error(40029, "invalid code");
    if (c.Host != TrustedDomain) return Error(50001, "redirect_url not trusted");

    app.Logger.LogInformation("code 换出：{Who}", c.Who);
    if (c.Who == "external")
    {
        return Results.Json(new { errcode = 0, errmsg = "ok", openid = "oMOCK" + code[^8..] });
    }
    return Results.Json(new { errcode = 0, errmsg = "ok", userid = c.Who });
});

// ===== ⑤ 读成员（真实地址 .../cgi-bin/user/get），和新建的自建应用一样不返回手机号 =====
app.MapGet("/cgi-bin/user/get", (string? access_token, string? userid) =>
{
    if (!TokenOk(access_token)) return Error(40014, "invalid access_token");
    if (userid == null || !members.TryGetValue(userid, out var m)) return Error(60111, "userid not found");

    return Results.Json(new
    {
        errcode = 0, errmsg = "ok",
        userid, name = m.Name, department = m.Departments, main_department = m.Departments[0], status = 1
    });
});

// ===== ⑥ 读单个部门（真实地址 .../cgi-bin/department/get） =====
app.MapGet("/cgi-bin/department/get", (string? access_token, int? id) =>
{
    if (!TokenOk(access_token)) return Error(40014, "invalid access_token");
    if (id == null || !departments.TryGetValue(id.Value, out var d)) return Error(60123, "invalid party id");

    return Results.Json(new
    {
        errcode = 0, errmsg = "ok",
        department = new { id, name = d.Name, parentid = d.ParentId, order = 100 }
    });
});

app.MapGet("/", () => "模拟企业微信正在运行（只在本机开发时使用）");

app.Run();
