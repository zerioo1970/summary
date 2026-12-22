// Ch25Demo\Program.cs（练习 1 参考答案：上传前先检查报表截图，发图片再补一句文字说明）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// ① 先在本地检查文件，不合格就不调接口：存在、是 JPG/PNG、大于 5 字节、不超过 10MB
string picture = "report-20261216.png";
if (!File.Exists(picture)) { Console.WriteLine($"找不到 {picture}"); return; }
string ext = Path.GetExtension(picture).ToLowerInvariant();
if (ext is not (".png" or ".jpg" or ".jpeg")) { Console.WriteLine($"图片消息只支持 JPG、PNG，{picture} 是 {ext}"); return; }
long size = new FileInfo(picture).Length;
if (size <= 5 || size > 10 * 1024 * 1024) { Console.WriteLine($"{picture} 有 {size} 字节，要大于 5 字节、不超过 10MB"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 上传（第 24 章第 2 步的写法，文件名换成变量）
byte[] bytes = File.ReadAllBytes(picture);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{picture}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;

// ④ 发图片
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "image",
    image = new { media_id = mediaId },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送图片失败：" + sendJson.ToJsonString()); return; }

// ⑤ 图片消息不能带文字，紧接着发一条文本说明（第 19 章）
var textResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new { content = "以上是 12 月 16 日的销售日报截图，有问题请在群里提出。" },
}, json);
var textJson = await textResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)textJson!["errcode"]! != 0) { Console.WriteLine("图片已发出，文字说明发送失败：" + textJson.ToJsonString()); return; }
Console.WriteLine($"已把 {picture}（{size} 字节）和文字说明发到 proj2026");
