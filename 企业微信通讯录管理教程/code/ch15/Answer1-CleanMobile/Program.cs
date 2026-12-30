// Ch15Demo\Program.cs（练习 1 参考答案：先整理手机号格式再查）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 人事系统里各种写法的手机号
string[] raw = { "138 0000 0003", "138-0000-0004", "+86 13800000005", "8613800000002", "1380000000" };

foreach (var m in raw)
{
    // ① 只留数字；13 位且以 86 开头的，去掉 86
    string digits = new string(m.Where(char.IsDigit).ToArray());
    if (digits.Length == 13 && digits.StartsWith("86"))
        digits = digits[2..];

    // ② 不是 1 开头的 11 位数字就不查：查错的次数太多会被限制调用（15.3）
    if (digits.Length != 11 || digits[0] != '1')
    {
        Console.WriteLine($"{m}\t→ 格式不对，没有查询");
        continue;
    }

    var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile = digits });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;
    if (errcode == 0)
        Console.WriteLine($"{m}\t→ {digits}\t→ {r["userid"]}");
    else if (errcode == 46004)
        Console.WriteLine($"{m}\t→ {digits}\t→ 企业微信里没有");
    else
    {
        Console.WriteLine($"查询出错，程序停止：{r.ToJsonString()}");
        return;
    }
}
