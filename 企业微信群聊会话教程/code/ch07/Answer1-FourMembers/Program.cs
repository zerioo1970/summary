// Ch07Demo\Program.cs（练习 1 参考答案：4 个成员建群，输出人数）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 成员名单先放进一个数组变量，请求体和后面的输出都用它
string[] members = { "zhangsan", "lisi", "wangwu", "zhaoliu" };

var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "华东区项目协调群",
    owner = "wangwu",
    userlist = members,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ 人数就是请求里 userlist 的个数，建群的返回里没有人数
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
Console.WriteLine($"成员 {members.Length} 人：{string.Join("、", members)}");
