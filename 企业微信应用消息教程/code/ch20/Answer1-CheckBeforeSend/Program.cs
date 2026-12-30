// Ch20Demo\Program.cs（练习 1：发送前先在本地检查图片，发图后再补一条文字说明）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 本地检查放在最前面：不合格就连 token 都不取，不产生任何请求
string fileName = "report-20261216.png";
if (!File.Exists(fileName)) { Console.WriteLine($"找不到文件 {fileName}"); return; }
string ext = Path.GetExtension(fileName).ToLowerInvariant();
if (ext is not (".png" or ".jpg" or ".jpeg")) { Console.WriteLine($"图片消息只支持 JPG、PNG，{fileName} 是 {ext}"); return; }
long size = new FileInfo(fileName).Length;
if (size <= 5 || size > 10 * 1024 * 1024) { Console.WriteLine($"图片要大于 5 字节、不超过 10MB，{fileName} 是 {size} 字节"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传图片（第 19 章讲过）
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

// ③ 发图片
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "image",
    agentid = agentId,
    image = new { media_id = mediaId },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"图片发送失败：{result.ToJsonString(json)}"); return; }

// ④ 图片消息没有文字字段，说明文字另发一条文本消息（第 15 章）
var resp2 = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "以上是 12 月 16 日的销售日报截图，有问题请找张三。" },
}, json);
var result2 = await resp2.Content.ReadFromJsonAsync<JsonNode>();
// 第二条失败时说明图片已经发出，免得有人把图片再发一遍
if ((int)result2!["errcode"]! != 0) { Console.WriteLine($"图片已发出，文字说明发送失败：{result2.ToJsonString(json)}"); return; }
Console.WriteLine($"已把 {fileName}（{size} 字节）和文字说明发给销售部");
