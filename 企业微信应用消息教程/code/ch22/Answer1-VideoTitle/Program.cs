// Ch22Demo\Program.cs（练习 1：视频标题按型号和日期拼出来，超过 128 字节时自己截断并加「…」）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

string fileName = "product-demo.mp4";
string model = "US-300";
string title = $"{model} 超声设备开机演示（{DateTime.Today:yyyy-MM-dd} 更新，含探头连接、图像调节、故障代码说明和售后联系方式）";
string description = "客户现场演示前请先看一遍。";
string shortTitle = TrimToBytes(title, 128);
Console.WriteLine($"原标题 {Encoding.UTF8.GetByteCount(title)} 字节，发送的标题 {Encoding.UTF8.GetByteCount(shortTitle)} 字节：{shortTitle}");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，type=video（第 19 章讲过）
byte[] bytes = File.ReadAllBytes(fileName);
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

// ③ 发视频
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "video",
    agentid = agentId,
    video = new { media_id = (string)upJson["media_id"]!, title = shortTitle, description },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// 按 UTF-8 字节数截断：一个字一个字往上加，加上「…」（3 字节）会超就停。不会把一个汉字切成半个
static string TrimToBytes(string s, int max)
{
    if (Encoding.UTF8.GetByteCount(s) <= max) return s;
    var sb = new StringBuilder();
    foreach (var rune in s.EnumerateRunes())
    {
        if (Encoding.UTF8.GetByteCount(sb.ToString() + rune + "…") > max) break;
        sb.Append(rune);
    }
    return sb + "…";
}
