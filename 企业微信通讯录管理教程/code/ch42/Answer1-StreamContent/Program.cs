// Ch42Demo\Program.cs（练习 1 参考答案：用 StreamContent 边读文件边上传）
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

// 先准备一个文件。实际工作中这个文件通常已经在磁盘上了
File.WriteAllLines("members.csv", new[]
{
    "姓名,账号,手机号,所在部门,职位",
    "周八,zhouba,13900000006,2,销售员",
}, new UTF8Encoding(true));

// ① 打开文件流，不把整个文件读进 byte[]。using 保证上传完关闭文件
await using var fs = File.OpenRead("members.csv");
var file = new StreamContent(fs);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
{
    Name = "\"media\"",
    FileName = "\"members.csv\"",
};
// ② 文件长度从 FileStream.Length 取
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", fs.Length.ToString()));

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var resp = await http.PostAsync($"media/upload?access_token={syncToken}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"已上传 {fs.Length} 字节，media_id：{result["media_id"]}");
