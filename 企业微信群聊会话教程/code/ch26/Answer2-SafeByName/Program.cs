// Ch26Demo\Program.cs（练习 2 参考答案：文件名含「价格」的用保密消息，其他的用普通文件消息）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

string[] safeTypes = { ".txt", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".xml", ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
string[] files = { "销售日报.xlsx", "价格表.xlsx", "价格表.zip" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

foreach (string fileName in files)
{
    // ② 先决定 safe。价格类文件必须保密；格式不支持保密的价格文件宁可不发，也不当普通文件发出去
    int safe = fileName.Contains("价格") ? 1 : 0;
    string ext = Path.GetExtension(fileName).ToLowerInvariant();
    if (safe == 1 && !safeTypes.Contains(ext)) { Console.WriteLine($"{fileName}：价格类文件，但 {ext} 不支持保密消息，跳过"); continue; }

    // ③ 上传（第 1 步的写法）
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
    if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"{fileName}：上传失败 {upJson.ToJsonString()}"); continue; }

    // ④ 发送，safe 用上面算出来的值
    var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = "proj2026",
        msgtype = "file",
        file = new { media_id = (string)upJson["media_id"]! },
        safe,
    }, json);
    var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine($"{fileName}：发送失败 {sendJson.ToJsonString()}"); continue; }
    Console.WriteLine($"{fileName}：已发送，{(safe == 1 ? "保密消息" : "普通文件消息")}");
}
