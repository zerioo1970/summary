// Ch17Demo\Program.cs（练习 1 参考答案：逐个新增 3 个人，有人失败时接着加下一个）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var people = new[]
{
    (UserId: "zhouba", Name: "周八", Mobile: "13900000006", Dept: 2),
    (UserId: "wujiu", Name: "吴九", Mobile: "13800000002", Dept: 3),    // 手机号和李四重复
    (UserId: "zhengshi", Name: "郑十", Mobile: "13900000010", Dept: 4),
};

// 这几个错误码是这一个人的数据问题，记下来接着加下一个；其他错误（token、权限）直接停
var dataErrors = new Dictionary<int, string>
{
    [60102] = "账号已存在",
    [60104] = "手机号已被别人使用",
    [60106] = "邮箱已被别人使用",
    [60129] = "手机号和邮箱都为空",
};

int ok = 0;
foreach (var p in people)
{
    var resp = await http.PostAsJsonAsync($"user/create?access_token={syncToken}", new
    {
        userid = p.UserId,
        name = p.Name,
        mobile = p.Mobile,
        department = new[] { p.Dept },
        to_invite = false
    });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;

    if (errcode == 0) { ok++; Console.WriteLine($"{p.UserId}\t{p.Name}\t已新增"); }
    else if (dataErrors.TryGetValue(errcode, out var reason))
        Console.WriteLine($"{p.UserId}\t{p.Name}\t失败：{errcode} {reason}");
    else { Console.WriteLine($"调用出错，程序停止：{r.ToJsonString()}"); return; }
}
Console.WriteLine($"共 {people.Length} 人，成功 {ok} 人，失败 {people.Length - ok} 人");
