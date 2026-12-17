// Ch09Demo\Program.cs（第 3 步：每 1000 人一批，分批发送，每批单独检查）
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

// ① 取 access_token（第 5 章讲过）。一个 token 可以连续发好几批
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 和第 2 步同一份 1001 人的名单（998 个假账号只为凑人数，会进 invaliduser）
var users = new List<string> { "zhangsan", "lisi" };
users.AddRange(Enumerable.Range(1, 998).Select(i => $"test{i:D4}"));
users.Add("wangwu");
Console.WriteLine($"名单共 {users.Count} 人，每批最多 1000 人");

// Chunk(1000) 把名单切成若干个数组，每个最多 1000 个元素，最后一个可能不满
int batchNo = 0;
foreach (string[] batch in users.Chunk(1000))
{
    batchNo++;
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = string.Join("|", batch),
        msgtype = "text",
        agentid = agentId,
        text = new { content = "明天上午 9 点销售例会，请准时参加。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 每批单独判断：一批失败不影响下一批，所以用 continue 而不是 return
    if ((int)result!["errcode"]! != 0)
    {
        Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：发送失败 {result["errcode"]}");
        continue;
    }
    // 无效名单可能很长，这里只数个数；需要名单时把 invalid 整个记下来
    string invalid = $"{result["invaliduser"]}";
    int invalidCount = invalid == "" ? 0 : invalid.Split('|').Length;
    Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：已发送，msgid：{result["msgid"]}，无效 {invalidCount} 人");
}
