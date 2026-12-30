// Ch15Demo\Program.cs（第 2 步：给人事系统的员工逐个对上账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 假装这是从人事系统查出来的：工号、姓名、手机号
var employees = new[]
{
    (No: "E001", Name: "张三", Mobile: "13800000001"),
    (No: "E002", Name: "李四", Mobile: "13800000002"),
    (No: "E006", Name: "周八", Mobile: "13900000006"),   // 还没加进企业微信
};

var notFound = new List<string>();
foreach (var e in employees)
{
    var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile = e.Mobile });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;

    if (errcode == 0)
        Console.WriteLine($"{e.No}\t{e.Name}\t{e.Mobile}\t→ {r["userid"]}");
    else if (errcode == 46004)
        notFound.Add($"{e.No} {e.Name} {e.Mobile}");
    else
    {
        // ② 其他错误（token、权限、频率）继续查下去也是错，直接停
        Console.WriteLine($"{e.No} 查询出错，程序停止：{r.ToJsonString()}");
        return;
    }
}

Console.WriteLine($"共 {employees.Length} 人，对上 {employees.Length - notFound.Count} 人，企业微信里没有 {notFound.Count} 人：");
foreach (var x in notFound)
    Console.WriteLine("  " + x);
