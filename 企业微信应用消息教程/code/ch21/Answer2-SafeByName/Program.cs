// Ch21Demo\Program.cs（练习 2：文件名里有「工资」「报价」就用保密消息，格式不支持保密的不发）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

string[] files = { "销售日报.xlsx", "报价单-示例客户.pdf", "价格表.zip" };
string[] secretWords = { "工资", "报价", "价格" };
string[] safeTypes = { ".txt", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx",
                       ".xml", ".jpg", ".jpeg", ".png", ".bmp", ".gif" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

foreach (string fileName in files)
{
    bool isSecret = secretWords.Any(w => fileName.Contains(w));
    string ext = Path.GetExtension(fileName).ToLowerInvariant();
    // 敏感文件格式不支持保密时，宁可不发，也不退回成普通文件
    if (isSecret && !safeTypes.Contains(ext)) { Console.WriteLine($"{fileName}：敏感文件，{ext} 不支持保密消息，不发"); continue; }

    // ② 上传（第 19 章讲过）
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
    if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"{fileName}：上传失败 {upJson.ToJsonString(json)}"); continue; }

    // ③ safe 按文件名决定：敏感文件 1，其余 0
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "file",
        agentid = agentId,
        file = new { media_id = (string)upJson["media_id"]! },
        safe = isSecret ? 1 : 0,
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{fileName}：发送失败 {result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"{fileName}：已发送（{(isSecret ? "保密" : "普通")}）");
}
