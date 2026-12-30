// Ch21Demo\Program.cs（第 2 步：把张三的工资条作为保密消息发给他本人）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 官方文档列出的、文件保密消息支持的 14 种格式。不在表里的不发，先在本地拦住
string fileName = "工资条-张三-2026年11月.pdf";
string[] safeTypes = { ".txt", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx",
                       ".xml", ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
string ext = Path.GetExtension(fileName).ToLowerInvariant();
if (!safeTypes.Contains(ext)) { Console.WriteLine($"{fileName} 是 {ext} 格式，不能作为保密消息发送"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传（第 19 章讲过，和第 1 步相同）
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;

// ③ 和第 1 步只差一个字段：safe = 1，不能分享、显示水印
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",           // 工资条只发本人，不用部门、标签
    msgtype = "file",
    agentid = agentId,
    file = new { media_id = mediaId },
    safe = 1,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）。工资条发给一个人，invaliduser 不为空就等于没发到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
if ($"{result["invaliduser"]}" != "" || $"{result["unlicenseduser"]}" != "")
{
    Console.WriteLine($"张三没有收到：{result.ToJsonString(json)}");
    return;
}
Console.WriteLine($"{fileName} 已作为保密消息发给张三，msgid：{result["msgid"]}");
