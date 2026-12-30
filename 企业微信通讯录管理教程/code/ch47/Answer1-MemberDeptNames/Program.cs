// Ch47Demo\Program.cs（练习参考答案：导出部门和成员，输出每个人的部门名称）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 和第 46 章一样用自建应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// 要导出两次，把第 46 章第 2 步的流程写成本地函数：api 是接口名，listName 是文件里数组的名字
// 出错时打印原因，返回 null
async Task<List<JsonNode>?> Export(string api, string listName)
{
    string aesKey = RandomNumberGenerator.GetString(
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
    var resp = await http.PostAsJsonAsync($"{api}?access_token={appToken}", new { encoding_aeskey = aesKey });
    var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return null; }

    JsonNode? result = null;
    for (int i = 1; i <= 30; i++)
    {
        await Task.Delay(1000);
        result = await http.GetFromJsonAsync<JsonNode>($"export/get_result?access_token={appToken}&jobid={job["jobid"]}");
        if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return null; }
        int status = (int)result["status"]!;
        if (status == 2) break;
        if (status == 3) { Console.WriteLine($"{api} 任务失败"); return null; }
    }
    if ((int)result!["status"]! != 2) { Console.WriteLine($"{api} 30 秒内没有完成"); return null; }

    byte[] key = Convert.FromBase64String(aesKey + "=");
    using var aes = Aes.Create();
    aes.Key = key;
    var items = new List<JsonNode>();
    foreach (var file in result["data_list"]!.AsArray())
    {
        byte[] cipher = await http.GetByteArrayAsync((string)file!["url"]!);
        string md5 = Convert.ToHexString(MD5.HashData(cipher));
        if (cipher.Length != (int)file["size"]! || !md5.Equals((string)file["md5"]!, StringComparison.OrdinalIgnoreCase))
        { Console.WriteLine($"{api} 文件不完整"); return null; }
        byte[] plain = aes.DecryptCbc(cipher, key[..16], PaddingMode.None);
        int pad = plain[^1];
        if (pad < 1 || pad > 32) { Console.WriteLine($"{api} 解密结果不对"); return null; }
        foreach (var x in JsonNode.Parse(Encoding.UTF8.GetString(plain, 0, plain.Length - pad))![listName]!.AsArray())
            items.Add(x!);
    }
    return items;
}

// ① 先导出部门，建「部门 ID → 名称」字典（和第 26 章练习 1 的字典一样，只是来源换成了导出文件）
var depts = await Export("export/department", "department");
if (depts == null) return;
var deptNames = depts.ToDictionary(d => (int)d["id"]!, d => (string)d["name"]!);

// ② 再导出成员，部门 ID 查字典换成名称
var users = await Export("export/simple_user", "userlist");
if (users == null) return;
foreach (var u in users)
{
    var names = u["department"]!.AsArray().Select(x => deptNames.GetValueOrDefault((int)x!, $"部门{x}"));
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t{string.Join("、", names)}");
}
Console.WriteLine($"共 {users.Count} 人，{depts.Count} 个部门");
