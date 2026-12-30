// Ch43Demo\Program.cs（第 2 步：上传 CSV，提交增量导入任务，马上查一次）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 导入是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 生成 CSV（同第 1 步）
var people = new[]
{
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "吴九", UserId: "wujiu", Mobile: "13900000007", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售主管"),
    (Name: "郑十", UserId: "zhengshi", Mobile: "13800000001", Depts: new[] { 2 }, Position: "销售员"),
};
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people)
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

// ③ 上传（第 42 章第 2 步的写法）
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
string mediaId = (string)up["media_id"]!;
Console.WriteLine($"已上传，media_id：{mediaId}");

// ④ 提交增量导入任务。to_invite = false：新成员先不发邀请（第 17 章）
var resp = await http.PostAsJsonAsync($"batch/syncuser?access_token={syncToken}", new { media_id = mediaId, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(job!.ToJsonString());
if ((int)job["errcode"]! != 0) return;
string jobId = (string)job["jobid"]!;

// ⑤ 马上查一次任务结果
var r = await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={syncToken}&jobid={jobId}");
Console.WriteLine(r!.ToJsonString());

// ⑥ 再看看企业里现在有几个人
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
var ids = list!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"现在企业共 {ids.Count} 人：{string.Join(", ", ids)}");
