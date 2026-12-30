// Ch43Demo\Program.cs（练习 2 参考答案：文件只有「账号,禁用」两列，用增量导入禁用孙七）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 导入用它
string appSecret = "自建应用的Secret";    // 读成员详情（user/get）用它，第 14 章

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 只有两列。姓名、手机号、部门这些列文件里没有，企业微信不会去改
var sb = new StringBuilder();
sb.AppendLine("账号,禁用");
sb.AppendLine("sunqi,1");          // 模板说明：0 启用，1 禁用
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

// ② 上传
var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"media\"", FileName = "\"members.csv\"" };
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);
var upResp = await http.PostAsync($"media/upload?access_token={syncToken}&type=file", form);
var up = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)up!["errcode"]! != 0) { Console.WriteLine(up.ToJsonString()); return; }

// ③ 提交并轮询
var resp = await http.PostAsJsonAsync($"batch/syncuser?access_token={syncToken}", new { media_id = (string)up["media_id"]!, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;

JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={syncToken}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    if ((int)result["status"]! == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}
Console.WriteLine("导入结果：" + result["result"]!.ToJsonString());

// ④ 用自建应用的 token 读孙七的详情，看 status（2 = 已禁用）和姓名、手机号有没有被改
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=sunqi");
Console.WriteLine($"sunqi：姓名 {u!["name"]}，手机 {u["mobile"]}，部门 {u["department"]!.ToJsonString()}，status {u["status"]}");
