// Ch48Demo\Program.cs（练习参考答案：把标签里的部门展开成人）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 和第 36 章读标签一样，用自建应用的 Secret
int tagId = 2;                          // 换成你的标签 ID

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// 要导出两次，把第 46 章第 2 步的流程写成本地函数（和第 47 章练习 1 一样）。
// 标签文件里不只一个数组，所以这里返回每个文件解密后的整个 JSON，由调用的地方取字段；出错时返回 null
async Task<List<JsonNode>?> Export(string api, JsonObject body)
{
    string aesKey = RandomNumberGenerator.GetString(
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
    body["encoding_aeskey"] = aesKey;
    var resp = await http.PostAsJsonAsync($"{api}?access_token={appToken}", body);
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
        items.Add(JsonNode.Parse(Encoding.UTF8.GetString(plain, 0, plain.Length - pad))!);
    }
    return items;
}

// ① 导出标签成员。请求体要按条件加字段，用 JsonObject（第 8 章）
var tagFiles = await Export("export/taguser", new JsonObject { ["tagid"] = tagId });
if (tagFiles == null) return;
string tagName = (string)tagFiles[0]["tagname"]!;
var direct = tagFiles.SelectMany(f => f["userlist"]!.AsArray()).Select(u => (string)u!["userid"]!).ToList();
var parties = tagFiles.SelectMany(f => f["partylist"]!.AsArray()).Select(p => (int)p!).ToList();

// ② 导出全部成员，找出 department 和 partylist 有交集的人
var userFiles = await Export("export/simple_user", new JsonObject());
if (userFiles == null) return;
var users = userFiles.SelectMany(f => f["userlist"]!.AsArray()).ToList();
var names = users.ToDictionary(u => (string)u!["userid"]!, u => (string)u!["name"]!);
var viaDept = users
    .Where(u => u!["department"]!.AsArray().Any(d => parties.Contains((int)d!)))
    .Select(u => (string)u!["userid"]!)
    .ToList();

// ③ 合并，去重：一个人可能既是直接加进来的，又在加进来的部门里
var all = direct.Concat(viaDept).Distinct().ToList();
Console.WriteLine($"标签：{tagName}，直接加入 {direct.Count} 人，加入的部门 {string.Join("、", parties)} 里有 {viaDept.Count} 人");
foreach (var id in all)
{
    string how = direct.Contains(id) && viaDept.Contains(id) ? "直接加入，也在部门里"
               : direct.Contains(id) ? "直接加入" : "在部门里";
    Console.WriteLine($"{id}\t{names.GetValueOrDefault(id, "")}\t{how}");
}
Console.WriteLine($"去重后共 {all.Count} 人");
