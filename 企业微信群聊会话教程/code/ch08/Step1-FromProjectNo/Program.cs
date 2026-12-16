// Ch08Demo\Program.cs（第 1 步：用项目编号生成 chatid）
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

// ② 业务数据：项目编号和项目名（实际项目里从立项表读出来）
string projectNo = "2027001";
string projectName = "2027年彩超新品项目";

// 命名规则：proj + 项目编号。以后只要知道项目编号，就能算出这个群的 chatid
string chatId = "proj" + projectNo;

// ③ 建群时把 chatid 一起传过去
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = projectName + "群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"建群成功，chatid：{result["chatid"]}（自己算的是 {chatId}）");
