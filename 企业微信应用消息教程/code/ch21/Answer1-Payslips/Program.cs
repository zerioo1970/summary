// Ch21Demo\Program.cs（练习 1：每人只收到自己的工资条，全部用保密消息）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 账号 → 工资条文件。实际工作中从工资系统导出，再从数据库查账号（第 14 章）
var payslips = new (string UserId, string FileName)[]
{
    ("zhangsan", "工资条-张三-2026年11月.pdf"),
    ("lisi",     "工资条-李四-2026年11月.pdf"),
    ("sunqi",    "工资条-孙七-2026年11月.pdf"),   // 故意没准备这个文件
};

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）。一次取，循环里共用
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

int ok = 0;
foreach (var (userId, fileName) in payslips)
{
    // 一个人出问题，用 continue 跳过，不影响后面的人
    if (!File.Exists(fileName)) { Console.WriteLine($"{userId}：找不到 {fileName}，跳过"); continue; }

    // ② 上传（第 19 章讲过）。每个人的文件不同，所以每人上传一次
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
    if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"{userId}：上传失败 {upJson.ToJsonString(json)}"); continue; }

    // ③ touser 只写这一个人，safe = 1
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = userId,
        msgtype = "file",
        agentid = agentId,
        file = new { media_id = (string)upJson["media_id"]! },
        safe = 1,
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{userId}：发送失败 {result.ToJsonString(json)}"); continue; }
    if ($"{result["invaliduser"]}" != "") { Console.WriteLine($"{userId}：不在可见范围内，没收到"); continue; }
    Console.WriteLine($"{userId}：已发送 {fileName}");
    ok++;
}
Console.WriteLine($"共 {payslips.Length} 人，成功 {ok} 人");
