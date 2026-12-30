// Ch07Demo\Program.cs（练习 2：发给一组人，输出「成功 N 人」和失败名单）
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

// 要通知的人。实际项目里这份名单来自数据库（第 14 章）
string[] users = ["zhangsan", "lisi", "zhaoliu", "sunqi", "nobody"];

// ② 发消息：多个人用 | 连起来（第 9 章细讲）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", users),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "本月考勤表已出，请在 25 日前确认。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ errcode 不是 0：一个人都没发出去（比如全部无效时的 81013）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }

// 返回包里的账号统一是小写，比较前把名单也转成小写。字段不存在和空字符串一样处理
string[] invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries);
string[] unlicensed = $"{result["unlicenseduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries);
var ok = users.Where(u => !invalid.Contains(u.ToLower()) && !unlicensed.Contains(u.ToLower())).ToList();

Console.WriteLine($"msgid：{result["msgid"]}");
Console.WriteLine($"成功 {ok.Count} 人：{string.Join("、", ok)}");
Console.WriteLine($"失败 {invalid.Length + unlicensed.Length} 人：");
foreach (var u in invalid) Console.WriteLine($"  {u}（invaliduser：不在可见范围内，或账号不存在）");
foreach (var u in unlicensed) Console.WriteLine($"  {u}（unlicenseduser：没有基础接口许可）");
