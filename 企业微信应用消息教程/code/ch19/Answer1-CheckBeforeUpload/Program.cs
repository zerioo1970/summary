// Ch19Demo\Program.cs（练习 1：按扩展名选 type，上传前先在本地检查大小）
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

// ② 文件名从命令行参数来，例如 dotnet run -- sales-chart.png price-notice.txt
foreach (string fileName in args)
{
    // 官方文档的限制：图片 JPG/PNG 10MB、语音 AMR 2MB、视频 MP4 10MB、其他普通文件 20MB
    var (type, maxBytes) = Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" or ".png" => ("image", 10 * 1024 * 1024),
        ".amr" => ("voice", 2 * 1024 * 1024),
        ".mp4" => ("video", 10 * 1024 * 1024),
        _ => ("file", 20 * 1024 * 1024),
    };
    long size = new FileInfo(fileName).Length;
    if (size <= 5) { Console.WriteLine($"{fileName}：{size} 字节，必须大于 5 个字节，不上传"); continue; }
    if (size > maxBytes) { Console.WriteLine($"{fileName}：{size} 字节，超过 {type} 的上限 {maxBytes} 字节，不上传"); continue; }

    using var form = new MultipartFormDataContent();
    form.Add(new ByteArrayContent(File.ReadAllBytes(fileName)), "media", fileName);
    var resp = await http.PostAsync($"media/upload?access_token={token}&type={type}", form);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{fileName}：上传失败 {result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"{fileName}：{size} 字节，type={result["type"]}，media_id：{result["media_id"]}");
}
