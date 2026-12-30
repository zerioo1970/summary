// Ch07Demo\Program.cs（第 2 步：errcode 是 0 也可能有人没收到，逐个看返回字段）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 故意把对的和错的接收人混在一起发（toparty、totag 第 10、11 章细讲）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan|sunqi|nobody",   // 张三；孙七不在可见范围；nobody 这个账号不存在
    toparty = "3|99",                   // 3 华东区；99 这个部门不存在
    totag = "1|9",                      // 1 值班人员；9 这个标签不存在
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点消防演练。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// 先看整个返回，再逐个字段看
Console.WriteLine(result!.ToJsonString(json));
Console.WriteLine($"errcode        ：{result["errcode"]}");
Console.WriteLine($"invaliduser    ：{result["invaliduser"]}");
Console.WriteLine($"invalidparty   ：{result["invalidparty"]}");
Console.WriteLine($"invalidtag     ：{result["invalidtag"]}");
Console.WriteLine($"unlicenseduser ：{result["unlicenseduser"]}");
Console.WriteLine($"msgid          ：{result["msgid"]}");

// ③ 字段不存在时怎么判断：拿一段没有 invaliduser 字段的 JSON 试
var noField = JsonNode.Parse("""{"errcode":0,"errmsg":"ok","msgid":"abc"}""")!;
Console.WriteLine($"没有这个字段时：节点是 null 吗 {noField["invaliduser"] is null}，插值后和 \"\" 相等吗 {$"{noField["invaliduser"]}" == ""}");
Console.WriteLine($"字段是空字符串时：插值后和 \"\" 相等吗 {$"{JsonNode.Parse("""{"invaliduser":""}""")!["invaliduser"]}" == ""}");
