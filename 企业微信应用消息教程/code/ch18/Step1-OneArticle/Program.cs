// Ch18Demo\Program.cs（第 1 步：发一条带图片的图文消息）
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

// ② news.articles 是一个数组，这里只放一条。图片只给地址，企业微信自己去下载
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",                 // 部门 2 销售部，含下级部门华东区（第 10 章）
    msgtype = "news",
    agentid = agentId,
    news = new
    {
        articles = new[]
        {
            new
            {
                title = "2026 年度销售大会日程公布",
                description = "12 月 28 日 9:00，总部 3 楼大会议室，请各区域负责人提前 15 分钟到场",
                url = "https://www.example.com/notice/2026-sales-meeting",   // 点了打开的页面
                // 图片地址要公网能访问；这是官方文档示例里的图片
                picurl = "https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png",
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
