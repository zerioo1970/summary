// Ch23Demo\Program.cs（练习 1：一条 mpnews 里放两篇文章，共用一张封面，只上传一次）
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

// ② 上传封面（第 19 章讲过）。两篇用同一个 media_id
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

// ③ articles 数组放两个元素。两个元素的字段名、类型完全一样，new[] 才能推断出同一个匿名类型（第 24 章细讲）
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
                thumb_media_id = mediaId,
                author = "财务部",
                content = "<p>自 2027 年 1 月 1 日起，市内交通每天包干 80 元，报销时限缩短为 15 天。</p>",
                digest = "2027 年 1 月 1 日起执行",
            },
            new
            {
                title = "报销常见问题（12 问）",
                thumb_media_id = mediaId,
                author = "财务部",
                content = "<p><b>问：</b>包干的 80 元要不要发票？</p><p><b>答：</b>不需要，按出差天数自动计算。</p>",
                digest = "包干、发票、超期怎么办",
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"两篇已发送，msgid：{result["msgid"]}");
