// Ch15Demo\Program.cs（练习 2 参考答案：对照结果保存成 CSV，查不到的另存一个文件）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var employees = new[]
{
    (No: "E001", Name: "张三", Mobile: "13800000001"),
    (No: "E002", Name: "李四", Mobile: "13800000002"),
    (No: "E003", Name: "王五", Mobile: "13800000003"),
    (No: "E006", Name: "周八", Mobile: "13900000006"),
    (No: "E007", Name: "吴九", Mobile: "13900000007"),
};

var matched = new List<string> { "工号,姓名,手机号,账号" };
var notFound = new List<string> { "工号,姓名,手机号" };

foreach (var e in employees)
{
    var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile = e.Mobile });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;
    if (errcode == 0)
        matched.Add($"{e.No},{e.Name},{e.Mobile},{r["userid"]}");
    else if (errcode == 46004)
        notFound.Add($"{e.No},{e.Name},{e.Mobile}");
    else
    {
        Console.WriteLine($"查询出错，程序停止：{r.ToJsonString()}");
        return;
    }
}

// UTF-8 带 BOM，Excel 直接打开中文不乱码
var utf8Bom = new System.Text.UTF8Encoding(true);
File.WriteAllLines("matched.csv", matched, utf8Bom);
File.WriteAllLines("notfound.csv", notFound, utf8Bom);
Console.WriteLine($"对上 {matched.Count - 1} 人，已保存到 {Path.GetFullPath("matched.csv")}");
Console.WriteLine($"没有 {notFound.Count - 1} 人，已保存到 {Path.GetFullPath("notfound.csv")}");
