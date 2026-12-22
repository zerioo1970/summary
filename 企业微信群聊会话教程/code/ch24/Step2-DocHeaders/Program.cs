// Ch24Demo\Program.cs（第 2 步：照官方文档的请求示例写各个头，发之前打印出来看）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

byte[] bytes = File.ReadAllBytes("sales-chart.png");

// ② 文件部分：Content-Disposition 整行自己写，和文档示例一样带 name、filename、filelength
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"sales-chart.png\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

// ③ 分隔线自己定。.NET 默认会给 boundary 加双引号，文档示例里没有，这里改成和文档一样
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

// ④ 发之前看看请求头和文件部分的头。文件内容是二进制，打印出来是乱码，只打印长度
Console.WriteLine($"Content-Type: {form.Headers.ContentType}");
Console.WriteLine($"Content-Length: {form.Headers.ContentLength}");
Console.Write(file.Headers);
Console.WriteLine($"（文件内容 {bytes.Length} 字节）");

var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"上传成功，media_id：{result["media_id"]}");
