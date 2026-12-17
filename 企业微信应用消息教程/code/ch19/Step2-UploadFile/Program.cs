// Ch19Demo\Program.cs（第 2 步：用 StreamContent 上传普通文件，各个头照官方文档的示例写）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 输出含中文的 JSON 时不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 文件不整个读进内存，用流边读边发；大文件（最大 20MB）也不占太多内存
string fileName = "price-notice.txt";
using var stream = File.OpenRead(fileName);
var file = new StreamContent(stream);

// ③ 文件部分的头：Content-Disposition 整行自己写，和文档示例一样带 name、filename、filelength
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={stream.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

// ④ 分隔线自己定，请求头里的 boundary 不加引号，和文档示例一样
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

// ⑤ 发之前看看请求头和文件部分的头
Console.WriteLine($"Content-Type: {form.Headers.ContentType}");
Console.Write(file.Headers);
Console.WriteLine($"（文件内容 {stream.Length} 字节）");

// ⑥ Excel、PDF、Word、txt 都属于普通文件，type=file
var resp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString(json));
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"上传成功，media_id：{result["media_id"]}（3 天内有效）");
