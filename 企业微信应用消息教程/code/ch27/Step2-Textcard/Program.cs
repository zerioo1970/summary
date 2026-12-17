// Ch27Demo\Program.cs（第 2 步：文本卡片的标题和描述里也能转译）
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

// ② 文本卡片（第 17 章）：官方列出 title、description 两个字段支持 id 转译，url 不在列表里
string applicant = "wangwu";
int deptId = 3;
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "textcard",
    agentid = agentId,
    textcard = new
    {
        title = $"$userName={applicant}$ 的请假申请",
        description = $"部门：$departmentName={deptId}$\n时间：3 月 9 日至 3 月 10 日\n点开卡片审批",
        url = "https://example.com/leave/QJ20260309",
        btntxt = "去审批",
    },
    enable_id_trans = 1,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
