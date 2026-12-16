// Ch28Demo\Program.cs（练习 1：正文里放一张表格）
using System.Net.Http.Headers;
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

// ② 上传封面图：和第 25 章上传图片完全一样，type=image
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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string thumbId = (string)upJson["media_id"]!;
Console.WriteLine($"① 封面上传成功，media_id：{thumbId}");

// ③ 正文里放一张表格。border、cellpadding 写在标签上，不依赖样式表
string content = """
    <p>二期各小组负责人和截止日期如下：</p>
    <table border="1" cellpadding="6" style="border-collapse:collapse">
      <tr><th>小组</th><th>负责人</th><th>截止日期</th></tr>
      <tr><td>硬件</td><td>李四</td><td>5 月 10 日</td></tr>
      <tr><td>软件</td><td>王五</td><td>5 月 20 日</td></tr>
      <tr><td>培训</td><td>张三</td><td>5 月 31 日</td></tr>
    </table>
    <p>项目办公室</p>
    """;

// ④ 发 mpnews：articles 是数组，这里只放一篇
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "mpnews",
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "超声项目二期分工表",              // 必填，不超过 128 个字节
                thumb_media_id = thumbId,                  // 必填，封面图的 media_id
                author = "项目办公室",                      // 可以不写，不超过 64 个字节
                content,                                   // 必填，正文 HTML，不超过 666K 个字节
                digest = "硬件、软件、培训三个小组的负责人和截止日期",
            },
        },
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("② mpnews 图文已发到 proj2026（2026年超声项目群）");
