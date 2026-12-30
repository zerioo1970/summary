// Ch09Demo\Program.cs（练习 2：2500 个账号分 3 批发送，最后汇总）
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

// ② 演示用的 2500 人名单：先生成 2500 个假账号，再把其中三个位置换成真实账号。
//    第 1 批有 zhangsan、lisi，第 2 批全是假账号，第 3 批有 wangwu
var users = Enumerable.Range(1, 2500).Select(i => $"test{i:D4}").ToList();
users[0] = "zhangsan";
users[1] = "lisi";
users[2499] = "wangwu";

int batchNo = 0, okBatches = 0, failBatches = 0, invalidTotal = 0;
foreach (string[] batch in users.Chunk(1000))
{
    batchNo++;
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = string.Join("|", batch),
        msgtype = "text",
        agentid = agentId,
        text = new { content = "本月考勤表已出，请登录系统核对。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 每批单独判断，失败的批次记下来，接着发下一批
    if ((int)result!["errcode"]! != 0)
    {
        failBatches++;
        Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：发送失败 {result["errcode"]}，第一个账号 {batch[0]}");
        continue;
    }
    okBatches++;
    int invalidCount = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).Length;
    invalidTotal += invalidCount;
    Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：已发送，msgid：{result["msgid"]}，无效 {invalidCount} 人");
}
Console.WriteLine($"共 {users.Count} 人，分 {batchNo} 批：成功 {okBatches} 批，失败 {failBatches} 批，成功批次里无效 {invalidTotal} 人");
