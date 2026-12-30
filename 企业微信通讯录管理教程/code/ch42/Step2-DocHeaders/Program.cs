// Ch42Demo\Program.cs（第 2 步：照官方文档的请求示例写 multipart 的各个头，并打印出要发出去的内容）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

File.WriteAllLines("members.csv", new[]
{
    "姓名,账号,手机号,所在部门,职位",
    "周八,zhouba,13900000006,2,销售员",
}, new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

// ① 文件部分：Content-Disposition 写 name="media"、filename="…"、filelength=字节数，
//    Content-Type 写 application/octet-stream，和文档的请求示例一样
var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
{
    Name = "\"media\"",              // 自己加上双引号，.NET 才会原样输出 name="media"
    FileName = "\"members.csv\"",
};
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));

// ② 分隔线（boundary）自己定。.NET 默认会给它加双引号，文档示例里没有，这里改成和文档一样
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

// ③ 发之前先看看请求头和请求体长什么样
Console.WriteLine($"Content-Type: {form.Headers.ContentType}");
Console.WriteLine(await form.ReadAsStringAsync());

var resp = await http.PostAsync($"media/upload?access_token={syncToken}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"media_id：{result["media_id"]}");
