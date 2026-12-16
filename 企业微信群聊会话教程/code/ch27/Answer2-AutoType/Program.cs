// Ch27Demo\Program.cs（练习 2：按扩展名自动选择 type，上传后发到群里）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// 文件名从命令行参数读：dotnet run -- notice.amr
string fileName = args.Length > 0 ? args[0] : "product-demo.mp4";

// 扩展名 → 素材类型。四种 type 恰好和 msgtype 同名，上传和发送用同一个字符串
string type = Path.GetExtension(fileName).ToLowerInvariant() switch
{
    ".amr" => "voice",
    ".mp4" => "video",
    ".jpg" or ".jpeg" or ".png" => "image",
    _ => "file",              // 其他扩展名（包括 .mp3）当普通文件发，成员点开下载
};
Console.WriteLine($"{fileName} → type={type}");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，地址上的 type 用上面选出来的值
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type={type}", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;

// ③ 请求体里字段名要跟着 type 变（"video"、"voice"……），匿名对象写不出来，改用 JsonObject
var part = new JsonObject { ["media_id"] = mediaId };
if (type == "video") part["title"] = Path.GetFileNameWithoutExtension(fileName);   // 只有视频有标题
var body = new JsonObject
{
    ["chatid"] = "proj2026",
    ["msgtype"] = type,
    [type] = part,
};
Console.WriteLine(body.ToJsonString());

var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine($"已按 {type} 消息发到 proj2026");
