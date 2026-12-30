// Ch45Demo\Program.cs（练习 1 参考答案：全量覆盖部门后，把赵六移出部门 4，部门 4 自动删除）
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

// ① 两个任务按顺序做：先全量覆盖部门（没有部门 4），再增量导入成员（赵六只留在部门 3）
//    同一时间只能有一个导入任务（302008），所以第一个完成后才提交第二个
var jobs = new[]
{
    (Api: "batch/replaceparty", FileName: "departments.csv",
     Csv: "部门名称,部门ID,父部门ID,排序\n示例科技有限公司,1,0,\n销售部,2,1,\n华东大区,3,1,99998500\n市场部,5,1,\n"),
    (Api: "batch/syncuser", FileName: "members.csv",
     Csv: "账号,所在部门\nzhaoliu,3\n"),
};

foreach (var j in jobs)
{
    File.WriteAllText(j.FileName, j.Csv, new UTF8Encoding(true));
    byte[] bytes = File.ReadAllBytes(j.FileName);

    var file = new ByteArrayContent(bytes);
    file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"media\"", FileName = $"\"{j.FileName}\"" };
    file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));
    string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
    using var form = new MultipartFormDataContent(boundary);
    form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
    form.Add(file);
    var upResp = await http.PostAsync($"media/upload?access_token={syncToken}&type=file", form);
    var up = await upResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)up!["errcode"]! != 0) { Console.WriteLine(up.ToJsonString()); return; }

    // ② replaceparty 没有 to_invite 参数，syncuser 有
    string mediaId = (string)up["media_id"]!;
    object body = j.Api == "batch/syncuser" ? new { media_id = mediaId, to_invite = false } : new { media_id = mediaId };
    var resp = await http.PostAsJsonAsync($"{j.Api}?access_token={syncToken}", body);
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
    Console.WriteLine($"{j.Api} 完成：{result["result"]!.ToJsonString()}");

    // ③ 每个任务完成后看一次部门列表
    var sl = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
    Console.WriteLine("　现在的部门：" + string.Join("，", sl!["department_id"]!.AsArray().Select(d => (int)d!["id"]!)));
}
