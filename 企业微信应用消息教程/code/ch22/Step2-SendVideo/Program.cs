// Ch22Demo\Program.cs（第 2 步：上传产品演示视频 → 带标题和描述发给销售部）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 视频素材：MP4，不超过 10MB（官方文档 90253）
string fileName = "product-demo.mp4";
byte[] bytes = File.ReadAllBytes(fileName);
if (bytes.Length > 10 * 1024 * 1024) { Console.WriteLine($"{fileName} 有 {bytes.Length} 字节，视频不能超过 10MB"); return; }

// 标题不超过 128 字节、描述不超过 512 字节，超过会被自动截断。按 UTF-8 算，一个汉字 3 字节（第 15 章）
string title = "US-300 超声设备开机演示";
string description = "2 分钟看懂开机自检和探头连接，客户现场演示前请先看一遍。";
int titleBytes = Encoding.UTF8.GetByteCount(title), descBytes = Encoding.UTF8.GetByteCount(description);
Console.WriteLine($"title {titleBytes} 字节，description {descBytes} 字节");
if (titleBytes > 128 || descBytes > 512) Console.WriteLine("超过的部分会被截断");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，type=video（第 19 章讲过）
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=video", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，media_id：{mediaId}");

// ③ 发视频消息：video 里除了 media_id 还有可选的 title、description
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "video",
    agentid = agentId,
    video = new { media_id = mediaId, title, description },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"② 已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
