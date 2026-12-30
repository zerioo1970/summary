// Ch44Demo\Program.cs（练习 2 参考答案：全量覆盖时一个人都不删，名单外的人写进文件并禁用）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 全量覆盖是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）
string appSecret = "自建应用的Secret";    // 最后读孙七的详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 以它为准的名单。全量覆盖时，留下来的人也要把数据写对：文件里写了的字段完全以文件为准
var people = new[]
{
    (Name: "张三", UserId: "zhangsan", Mobile: "13800000001", Depts: new[] { 1, 2 }, Position: "销售经理"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "王五", UserId: "wangwu", Mobile: "13800000003", Depts: new[] { 3 }, Position: "区域经理"),
    (Name: "赵六", UserId: "zhaoliu", Mobile: "13800000004", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),
};

// ③ 预览：和企业里现有的人对比（第 1 步）
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var before = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var inFile = people.Select(p => p.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);
var inCorp = before.ToHashSet(StringComparer.OrdinalIgnoreCase);
var toAdd = people.Where(p => !inCorp.Contains(p.UserId)).Select(p => p.UserId).ToList();
var toDelete = before.Where(id => !inFile.Contains(id)).ToList();
Console.WriteLine($"企业现有 {before.Count} 人，文件里 {people.Length} 人");
Console.WriteLine($"将新增 {toAdd.Count} 人：{string.Join(", ", toAdd)}");

// ④ 名单外的人也写进文件，「禁用」列写 1：文件里有他们，企业微信就不会删除
//    这些人只知道账号（通讯录同步读不到姓名），其他格子留空
Console.WriteLine($"以下 {toDelete.Count} 人不在名单里，将被禁用（不删除）：{string.Join(", ", toDelete)}");
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位,禁用");
foreach (var p in people)
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position},0");
foreach (var id in toDelete)
    sb.AppendLine($",{id},,,,1");
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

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

// ⑦ 提交全量覆盖。请求体和 batch/syncuser 一样，只是地址不同
var resp = await http.PostAsJsonAsync($"batch/replaceuser?access_token={syncToken}", new { media_id = (string)up["media_id"]!, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑧ 轮询到完成（第 43 章）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={syncToken}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    if ((int)result["status"]! == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}
foreach (var row in result["result"]!.AsArray())
{
    int code = (int)row!["errcode"]!;
    Console.WriteLine(code == 0 ? $"{row["userid"]}\t成功" : $"{row["userid"]}\t失败：{code} {row["errmsg"]}");
}

// ⑨ result 里没有「删了谁」，用前后两次 user/list_id 对比得出
var afterResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var afterList = await afterResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)afterList!["errcode"]! != 0) { Console.WriteLine(afterList.ToJsonString()); return; }
var after = afterList["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var added = after.Except(before, StringComparer.OrdinalIgnoreCase).ToList();
var deleted = before.Except(after, StringComparer.OrdinalIgnoreCase).ToList();
Console.WriteLine($"完成。实际新增 {added.Count} 人：{string.Join(", ", added)}；实际删除 {deleted.Count} 人：{string.Join(", ", deleted)}");
Console.WriteLine($"现在企业共 {after.Count} 人：{string.Join(", ", after)}");

// ⑩ 用自建应用的 token 看被禁用的人
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
foreach (var id in toDelete)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={(string)appJson["access_token"]!}&userid={id}");
    Console.WriteLine($"{id}：姓名 {u!["name"]}，status {u["status"]}");
}
