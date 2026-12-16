// Ch08Demo\Program.cs（练习 1 参考答案：部门编号 + 年份拼成 chatid）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 两个部门：编号、名称、成员。华东区的编号里有横线，拼出来的 chatid 不合格
int year = 2027;
var depts = new[]
{
    (Code: "sales", Name: "销售部", Members: new[] { "zhangsan", "lisi" }),
    (Code: "hd-01", Name: "华东区", Members: new[] { "wangwu", "zhaoliu" }),
};

foreach (var d in depts)
{
    string chatId = d.Code + year;           // 例如 sales2027
    if (!Regex.IsMatch(chatId, "^[0-9a-zA-Z]{1,32}$"))
    {
        Console.WriteLine($"{d.Name}：chatid {chatId} 不合格，跳过");
        continue;                            // 一个不合格不影响下一个
    }

    var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
    {
        name = $"{d.Name}{year}年通知群",
        owner = d.Members[0],
        userlist = d.Members,
        chatid = chatId,
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{d.Name}：{result.ToJsonString()}"); continue; }
    Console.WriteLine($"{d.Name}：建群成功，chatid：{result["chatid"]}");
}
