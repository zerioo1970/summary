// Ch23Demo\Program.cs（第 1 步：上传封面 → 发一篇 mpnews 制度通知给销售部）
using System.Net.Http.Headers;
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

// ② 上传封面图，type=image（第 19 章讲过）。mpnews 的封面只能用 media_id，不能写网址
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
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 封面上传成功，media_id：{mediaId}");

// ③ 正文是 HTML，直接写在请求里，存进企业微信。C# 的原始字符串（三个双引号）里，HTML 的双引号不用转义
string content = """
    <p>各位同事：</p>
    <p>为规范出差费用报销，公司修订了《差旅费报销制度》，自 2027 年 1 月 1 日起执行。</p>
    <p><b>主要变化</b>：市内交通每天包干 80 元，不再逐张贴票；报销时限由 30 天缩短为 15 天。</p>
    <p style="color:#888888">财务部 2026 年 12 月 16 日</p>
    """;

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
                title = "差旅费报销制度修订通知",
                thumb_media_id = mediaId,                 // 封面：上传返回的 media_id
                author = "财务部",                        // 不超过 64 字节
                content_source_url = "https://oa.example.com/policy/travel-2027",   // 正文底部「阅读原文」的链接
                content,                                  // 正文 HTML，不超过 666K 字节
                digest = "市内交通改为包干，报销时限缩短为 15 天，2027 年 1 月 1 日起执行。",   // 卡片上的摘要
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"② 已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
