// Ch42Demo\Program.cs（第 1 步：生成一个 CSV 文件，上传到企业微信，取得 media_id）
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 第 43 章用这个文件导入成员，导入要用通讯录同步的 Secret，上传也用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 准备要上传的文件：一个两行的成员 CSV，带 BOM 的 UTF-8（和官方模板一样，第 43 章细讲）
File.WriteAllLines("members.csv", new[]
{
    "姓名,账号,手机号,所在部门,职位",
    "周八,zhouba,13900000006,2,销售员",
}, new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");
Console.WriteLine($"文件 members.csv，{bytes.Length} 字节");

// ③ 请求体是 multipart/form-data：里面放一个文件部分，名字必须叫 media，再带上文件名
using var form = new MultipartFormDataContent();
form.Add(new ByteArrayContent(bytes), "media", "members.csv");
Console.WriteLine($"Content-Type: {form.Headers.ContentType}");

// ④ type=file 写在网址上；PostAsync 直接发 form，不是 PostAsJsonAsync
var resp = await http.PostAsync($"media/upload?access_token={syncToken}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"media_id：{result["media_id"]}");
