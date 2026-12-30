// Ch22Demo\Program.cs（练习 2：按扩展名自动选 image、voice、video、file，并按各自的限制先检查）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

string[] files = args.Length > 0 ? args : new[] { "sales-chart.png", "notice.amr", "product-demo.mp4", "销售日报.xlsx" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

foreach (string fileName in files)
{
    byte[] bytes = File.ReadAllBytes(fileName);
    // 扩展名 → 素材类型和大小上限（官方文档 90253）
    (string kind, int limit) = Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" or ".png" => ("image", 10 * 1024 * 1024),
        ".amr" => ("voice", 2 * 1024 * 1024),
        ".mp4" => ("video", 10 * 1024 * 1024),
        _ => ("file", 20 * 1024 * 1024),
    };
    if (bytes.Length <= 5 || bytes.Length > limit) { Console.WriteLine($"{fileName}：{bytes.Length} 字节，{kind} 要大于 5 字节、不超过 {limit / 1024 / 1024}MB，跳过"); continue; }
    // 只看扩展名不够：MP3 改名成 .amr 也是 MP3。AMR 文件开头固定是 "#!AMR\n" 这 6 个字节
    if (kind == "voice" && Encoding.ASCII.GetString(bytes, 0, 6) != "#!AMR\n") { Console.WriteLine($"{fileName}：扩展名是 .amr，内容却不是 AMR，跳过"); continue; }

    // ② 上传（第 19 章讲过）
    var file = new ByteArrayContent(bytes);
    file.Headers.TryAddWithoutValidation("Content-Disposition",
        $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
    file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
    using var form = new MultipartFormDataContent(boundary);
    form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
    form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;   // 中文文件名（第 21 章）
    form.Add(file);

    var upResp = await http.PostAsync($"media/upload?access_token={token}&type={kind}", form);
    var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"{fileName}：上传失败 {upJson.ToJsonString(json)}"); continue; }

    // ③ 字段名随 kind 变，用 JsonObject（第 20 章练习 2）
    var content = new JsonObject { ["media_id"] = (string)upJson["media_id"]! };
    if (kind == "video") content["title"] = Path.GetFileNameWithoutExtension(fileName);
    var body = new JsonObject { ["touser"] = "zhangsan", ["msgtype"] = kind, ["agentid"] = agentId, [kind] = content };
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{fileName}：发送失败 {result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"{fileName}：按 {kind} 发送成功");
}
