// Ch19Demo\Program.cs（练习 2：上传后算出过期时间，记到 media-log.txt）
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

// ② 和第 1 步一样上传图片
using var form = new MultipartFormDataContent();
form.Add(new ByteArrayContent(File.ReadAllBytes("sales-chart.png")), "media", "sales-chart.png");
var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString(json)); return; }

// ③ created_at 在文档示例里是字符串形式的秒数，先转成 long 再转成本地时间
string mediaId = (string)result["media_id"]!;
long seconds = long.Parse((string)result["created_at"]!);
DateTime uploaded = DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime;
DateTime expires = uploaded.AddDays(3);
Console.WriteLine($"media_id：{mediaId}");
Console.WriteLine($"上传时间：{uploaded:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"过期时间：{expires:yyyy-MM-dd HH:mm:ss}（3 天内有效）");

// ④ 追加一行，Tab 分隔；文件不存在时会自动创建
File.AppendAllText("media-log.txt", $"{mediaId}\t{uploaded:yyyy-MM-dd HH:mm:ss}\t{expires:yyyy-MM-dd HH:mm:ss}\n");
Console.WriteLine("已追加到 media-log.txt");
