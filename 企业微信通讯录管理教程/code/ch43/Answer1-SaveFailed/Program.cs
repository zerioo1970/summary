// Ch43Demo\Program.cs（练习 1 参考答案：导入后把失败的行另存成 failed.csv，改好后可以直接重新导入）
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

// ② 生成 CSV：表头用官方模板的列名，所在部门写 ID、多个用分号分隔，带 BOM 的 UTF-8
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

// ③ 上传，取得 media_id（第 42 章）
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

// ④ 提交增量导入任务，拿到 jobid
var resp = await http.PostAsJsonAsync($"batch/syncuser?access_token={syncToken}", new { media_id = mediaId, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑤ 轮询：每 2 秒问一次，status 是 3 才算完成；最多问 30 次（约 1 分钟）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={syncToken}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    int status = (int)result["status"]!;
    Console.WriteLine($"第 {i} 次查询：status={status}，进度 {result["percentage"]}%");
    if (status == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}

// ⑥ 找出失败的账号和原因
var failed = result["result"]!.AsArray()
    .Where(row => (int)row!["errcode"]! != 0)
    .ToDictionary(row => (string)row!["userid"]!, row => $"{row!["errcode"]} {row["errmsg"]}");
if (failed.Count == 0) { Console.WriteLine("全部成功"); return; }

// ⑦ 从原名单里取出失败的那几行，表头不变，写成 failed.csv。原因只打印，不写进文件（模板里没有这一列）
var again = new StringBuilder();
again.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people.Where(p => failed.ContainsKey(p.UserId)))
{
    again.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
    Console.WriteLine($"{p.UserId}\t失败：{failed[p.UserId]}");
}
File.WriteAllText("failed.csv", again.ToString(), new UTF8Encoding(true));
Console.WriteLine($"已把 {failed.Count} 行失败的记录保存到 {Path.GetFullPath("failed.csv")}：");
Console.Write(File.ReadAllText("failed.csv"));
