// Ch16Demo\Program.cs（练习参考答案：不知道是哪种邮箱时，先查个人邮箱，查不到再查企业邮箱）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

string[] emails = { "zhangsan@example.com", "nobody@example.com", "不是邮箱" };
int misses = 0;   // 查错的次数，超过企业人数上限的 20% 会被限制 1 天

foreach (var raw in emails)
{
    string email = raw.Trim();
    if (!email.Contains('@') || !email.Contains('.'))
    {
        Console.WriteLine($"{raw}\t→ 格式不对，没有查询");
        continue;
    }

    string? userId = null;
    // ① 先查个人邮箱（2），查不到再查企业邮箱（1）
    foreach (int type in new[] { 2, 1 })
    {
        var resp = await http.PostAsJsonAsync($"user/get_userid_by_email?access_token={syncToken}",
            new { email, email_type = type });
        var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
        int errcode = (int)r!["errcode"]!;
        if (errcode == 0) { userId = (string)r["userid"]!; break; }
        if (errcode != 46004) { Console.WriteLine($"查询出错，程序停止：{r.ToJsonString()}"); return; }
        misses++;
    }
    Console.WriteLine($"{raw}\t→ {userId ?? "企业微信里没有"}");
}
Console.WriteLine($"查错 {misses} 次");
