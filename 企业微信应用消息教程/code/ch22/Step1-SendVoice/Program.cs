// Ch22Demo\Program.cs（第 1 步：上传一段 AMR 语音 → 发给「值班人员」标签）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 语音素材：仅支持 AMR，不超过 2MB，播放长度不超过 60 秒（官方文档 90253）
string fileName = "notice.amr";
byte[] bytes = File.ReadAllBytes(fileName);
if (bytes.Length > 2 * 1024 * 1024) { Console.WriteLine($"{fileName} 有 {bytes.Length} 字节，语音不能超过 2MB"); return; }
// 估算时长：12.2kbit/s 的 AMR 每 20 毫秒一帧、每帧 32 字节，文件头 6 字节。别的码率不准，只作参考
double seconds = (bytes.Length - 6) / 32 * 0.02;
Console.WriteLine($"{fileName}：{bytes.Length} 字节，约 {seconds:F1} 秒");
if (seconds > 60) { Console.WriteLine("语音不能超过 60 秒"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，type=voice（第 19 章讲过）
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=voice", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，media_id：{mediaId}");

// ③ 发语音消息：voice 里只有 media_id。语音消息没有 safe 参数（官方文档的参数表里没有）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    totag = "1",                   // 标签「值班人员」：李四、赵六（第 11 章）
    msgtype = "voice",
    agentid = agentId,
    voice = new { media_id = mediaId },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"② 已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
