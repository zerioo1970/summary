// Ch28Demo\Program.cs（第 2 步：正文从 HTML 文件读，发之前检查大小）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// ① 先读正文。notice.html 可以用任何编辑器写，保存成 UTF-8
string content = File.ReadAllText("notice.html");
int contentBytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"正文 notice.html，{contentBytes} 字节");

// 文档写的上限是 666K 个字节，没说 K 是 1000 还是 1024，按小的算
if (contentBytes > 666_000)
{
    Console.WriteLine("正文超过 666K 字节，请删减，或者把正文放到网站上改发 news（第 23 章）");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 上传封面图（同第 1 步）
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

// ④ 发 mpnews（同第 1 步，正文换成文件内容）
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
                title = "超声项目一期顺利验收",
                thumb_media_id = thumbId,
                author = "项目办公室",
                content,
                digest = "一期验收通过，4 月 20 日二期启动",
            },
        },
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("mpnews 图文已发到 proj2026（2026年超声项目群）");
