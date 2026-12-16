// Ch24Demo\Program.cs（练习 2 参考答案：上传后把 media_id 和过期时间记进 media-log.txt）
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

// ② 上传，写法和第 2 步一样
byte[] bytes = File.ReadAllBytes("sales-chart.png");
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"sales-chart.png\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ created_at 在文档示例里是带引号的字符串，先取成 string 再转 long
long createdAt = long.Parse((string)result["created_at"]!);

// ④ Unix 时间戳（1970-01-01 UTC 起的秒数）转成本地时间，加 3 天就是过期时间
var uploaded = DateTimeOffset.FromUnixTimeSeconds(createdAt).ToLocalTime();
var expires = uploaded.AddDays(3);

// ⑤ 追加一行到日志文件：media_id、上传时间、过期时间，用 Tab 分隔，Excel 能直接打开
File.AppendAllText("media-log.txt",
    $"{result["media_id"]}\t{uploaded:yyyy-MM-dd HH:mm:ss}\t{expires:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}");
Console.WriteLine($"media_id：{result["media_id"]}");
Console.WriteLine($"上传时间：{uploaded:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"过期时间：{expires:yyyy-MM-dd HH:mm:ss}（3 天内有效）");
Console.WriteLine("已追加到 media-log.txt");
