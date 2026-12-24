// Ch20Demo\Program.cs（练习 2：JPG、PNG 且不超过 10MB 就发图片，否则改成发文件）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

string fileName = args.Length > 0 ? args[0] : "weekly-chart.bmp";   // 可以在命令行换文件
long size = new FileInfo(fileName).Length;
string ext = Path.GetExtension(fileName).ToLowerInvariant();
// 上传的 type 和发送的 msgtype 必须是同一个词，所以只算一次，两处都用它
string kind = ext is ".png" or ".jpg" or ".jpeg" && size <= 10 * 1024 * 1024 ? "image" : "file";
Console.WriteLine($"{fileName}（{ext}，{size} 字节）→ 按 {kind} 发送");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传（第 19 章讲过），type 用上面算出的 kind
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type={kind}", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;

// ③ msgtype 和装内容的字段名都随 kind 变，匿名对象做不到，改用 JsonObject（第 6 章）
var body = new JsonObject
{
    ["toparty"] = "2",
    ["msgtype"] = kind,
    ["agentid"] = agentId,
    [kind] = new JsonObject { ["media_id"] = mediaId },
};
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已按 {kind} 发给销售部，msgid：{result["msgid"]}");
