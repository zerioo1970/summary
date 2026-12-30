// Ch42Demo\Program.cs（练习 2 参考答案：上传后算出 media_id 什么时候过期）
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

var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
{
    Name = "\"media\"",
    FileName = "\"members.csv\"",
};
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var resp = await http.PostAsync($"media/upload?access_token={syncToken}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ① created_at 在文档示例里是字符串形式的数字，先转成 long
long createdAt = long.Parse((string)result["created_at"]!);

// ② Unix 时间戳（从 1970-01-01 UTC 起的秒数）转成本地时间，加 3 天就是过期时间
var uploaded = DateTimeOffset.FromUnixTimeSeconds(createdAt).ToLocalTime();
Console.WriteLine($"media_id：{result["media_id"]}");
Console.WriteLine($"上传时间：{uploaded:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"过期时间：{uploaded.AddDays(3):yyyy-MM-dd HH:mm:ss}（3 天内有效）");
