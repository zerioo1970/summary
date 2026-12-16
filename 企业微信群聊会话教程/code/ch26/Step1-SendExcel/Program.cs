// Ch26Demo\Program.cs（第 1 步：上传「销售日报.xlsx」→ 作为文件消息发到 2026年超声项目群）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传。filename 就是群里显示的文件名，所以用中文原名
string fileName = "销售日报.xlsx";
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;   // 各部分的头按 UTF-8 写，中文文件名才不会变成问号
form.Add(file);

// ③ Excel 不是图片、语音、视频，type 用 file
var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，{fileName}（{bytes.Length} 字节），media_id：{mediaId}");

// ④ 发文件消息：msgtype 是 file，同名字段 file 里只有 media_id
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "file",
    file = new { media_id = mediaId },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine($"② 文件已发到 proj2026，群里显示的文件名：{fileName}");
