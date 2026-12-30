// Ch45Demo\Program.cs（第 2 步：生成部门 CSV，全量覆盖部门，把每个部门的 action 翻译成文字）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 全量覆盖部门是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 以它为准的组织架构（同第 1 步）。根部门 1 一定要写，上级填 0
var depts = new[]
{
    (Name: "示例科技有限公司", Id: 1, ParentId: 0, Order: 0),
    (Name: "销售部", Id: 2, ParentId: 1, Order: 0),
    (Name: "华东大区", Id: 3, ParentId: 1, Order: 99998500),
    (Name: "市场部", Id: 5, ParentId: 1, Order: 0),
};

// ③ 生成 CSV：表头照官方部门模板「部门名称,部门ID,父部门ID,排序」；排序为 0 时留空，表示不改排序
var sb = new StringBuilder();
sb.AppendLine("部门名称,部门ID,父部门ID,排序");
foreach (var d in depts)
    sb.AppendLine($"{d.Name},{d.Id},{d.ParentId},{(d.Order == 0 ? "" : d.Order.ToString())}");
File.WriteAllText("departments.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("departments.csv");
Console.Write(File.ReadAllText("departments.csv"));

// ④ 上传（第 42 章）
var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"media\"", FileName = "\"departments.csv\"" };
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);
var upResp = await http.PostAsync($"media/upload?access_token={syncToken}&type=file", form);
var up = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)up!["errcode"]! != 0) { Console.WriteLine(up.ToJsonString()); return; }

// ⑤ 提交全量覆盖部门。没有 to_invite 参数（部门不用邀请）
var resp = await http.PostAsJsonAsync($"batch/replaceparty?access_token={syncToken}", new { media_id = (string)up["media_id"]! });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑥ 轮询到完成（第 43 章）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={syncToken}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    if ((int)result["status"]! == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}

// ⑦ action 是几个二进制位「按位或」起来的：1 新建，2 改名，4 移动，8 改排序
var bits = new[] { (Bit: 1, Text: "新建部门"), (Bit: 2, Text: "更改名称"), (Bit: 4, Text: "移动部门"), (Bit: 8, Text: "修改排序") };
foreach (var row in result["result"]!.AsArray())
{
    int action = (int)row!["action"]!;
    int code = (int)row["errcode"]!;
    string what = action == 0 ? "没有变化" : string.Join("、", bits.Where(b => (action & b.Bit) != 0).Select(b => b.Text));
    Console.WriteLine($"部门 {row["partyid"]}\taction={action}\t{what}\t{(code == 0 ? "成功" : $"失败：{code} {row["errmsg"]}")}");
}

// ⑧ 再取一次部门列表核对
var sl = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)sl!["errcode"]! != 0) { Console.WriteLine(sl.ToJsonString()); return; }
Console.WriteLine("现在的部门：" + string.Join("，", sl["department_id"]!.AsArray().Select(d => $"{d!["id"]}（上级 {d["parentid"]}）")));
