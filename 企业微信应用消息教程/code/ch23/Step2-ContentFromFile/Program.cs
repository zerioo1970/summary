// Ch23Demo\Program.cs（第 2 步：正文从 HTML 文件读出来，safe = 2 仅限企业内分享）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 正文由行政人员用编辑器写好存成 HTML 文件，程序只负责读出来发送
string content = File.ReadAllText("差旅费报销制度.html", Encoding.UTF8);
int contentBytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"正文 {contentBytes} 字节");
// 文档写「不超过 666 K个字节」，这里按 666×1024 算（K 是 1000 还是 1024 ⚠ 未核实，留余量更稳）
if (contentBytes > 666 * 1024) { Console.WriteLine("正文超过 666K 字节，请删减或拆成几篇"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传封面图（第 19 章讲过）
string fileName = "cover.jpg";
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }

// ③ 发送。safe = 2：仅限在企业内分享，只有 mpnews 支持这个值
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "mpnews",
    agentid = agentId,
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "差旅费报销制度（2027 年版）",
                thumb_media_id = (string)upJson["media_id"]!,
                author = "财务部",
                content,
                digest = "住宿、交通标准和报销时限，2027 年 1 月 1 日起执行。",
            },
        },
    },
    safe = 2,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送（仅限企业内分享），msgid：{result["msgid"]}");
