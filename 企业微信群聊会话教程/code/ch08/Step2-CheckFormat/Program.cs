// Ch08Demo\Program.cs（第 2 步：建群前先在本地检查 chatid 的格式）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

string projectNo = "2027001";
string projectName = "2027年彩超新品项目";
string chatId = "proj" + projectNo;

// ① 先检查格式：只能是 0-9、a-z、A-Z，1 到 32 个字符。
//    不合格就不调接口，省得浪费一次调用，也能告诉用户具体哪里不对
if (!Regex.IsMatch(chatId, "^[0-9a-zA-Z]{1,32}$"))
{
    Console.WriteLine($"chatid 不合格：{chatId}（{chatId.Length} 个字符）");
    Console.WriteLine("只能用数字和英文字母，最长 32 个字符");
    return;
}
Console.WriteLine($"chatid 格式检查通过：{chatId}");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 建群（和第 1 步一样）
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = projectName + "群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
