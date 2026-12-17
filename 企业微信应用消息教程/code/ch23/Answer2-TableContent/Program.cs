// Ch23Demo\Program.cs（练习 2：正文里放一张住宿标准表格，并加「阅读原文」链接）
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 表格数据。实际工作中从 SQL Server 查出来（第 14 章）
var rows = new (string City, int Manager, int Staff)[]
{
    ("北京、上海、广州、深圳", 600, 450),
    ("省会城市", 500, 400),
    ("其他城市", 450, 350),
};

// ⓪ 拼 HTML 表格。数据里可能有 < > &，用 WebUtility.HtmlEncode 转义，免得把表格弄乱
var sb = new StringBuilder();
sb.Append("<p>2027 年起住宿标准如下（元/晚）：</p>");
sb.Append("<table border=\"1\" cellpadding=\"6\" style=\"border-collapse:collapse\">");
sb.Append("<tr><th>城市</th><th>经理</th><th>其他人员</th></tr>");
foreach (var r in rows)
    sb.Append($"<tr><td>{WebUtility.HtmlEncode(r.City)}</td><td>{r.Manager}</td><td>{r.Staff}</td></tr>");
sb.Append("</table><p>完整制度请点下方「阅读原文」。</p>");
string content = sb.ToString();
Console.WriteLine($"正文 {Encoding.UTF8.GetByteCount(content)} 字节");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传封面（第 19 章讲过）
string fileName = "cover.jpg";
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }

// ③ content_source_url：正文底部「阅读原文」打开的网页
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "mpnews",
    agentid = agentId,
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "2027 年住宿标准",
                thumb_media_id = (string)upJson["media_id"]!,
                author = "财务部",
                content_source_url = "https://oa.example.com/policy/travel-2027",
                content,
                digest = "一线城市经理 600 元/晚，其他人员 450 元/晚",
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
