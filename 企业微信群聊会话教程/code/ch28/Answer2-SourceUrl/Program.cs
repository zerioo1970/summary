// Ch28Demo\Program.cs（练习 2：加「阅读原文」链接）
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

// ③ 正文是一段 HTML。C# 11 起的原始字符串 """ … """ 里，双引号和换行都不用转义
string content = """
    <p>各位同事：</p>
    <p>2026 年超声项目一期已于 4 月 10 日通过客户验收，感谢大家三个月来的付出。</p>
    <p><b>下一步安排</b></p>
    <p>1. 4 月 15 日前提交一期总结；<br/>2. 4 月 20 日召开二期启动会，地点 3 楼会议室。</p>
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
                title = "超声项目一期顺利验收",            // 必填，不超过 128 个字节
                thumb_media_id = thumbId,                  // 必填，封面图的 media_id
                author = "项目办公室",                      // 可以不写，不超过 64 个字节
                content,                                   // 必填，正文 HTML，不超过 666K 个字节
                content_source_url = "https://www.example.com/news/2026/0410.html",   // 点「阅读原文」打开的网址
                digest = "一期验收通过，4 月 20 日二期启动", // 可以不写，列表里显示的摘要
            },
        },
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("② mpnews 图文已发到 proj2026（2026年超声项目群）");
