// Ch48Demo\Program.cs（第 1 步：导出一个标签的成员。流程和第 46 章一样，多一个 tagid）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 和第 36 章读标签一样，用自建应用的 Secret（48.2）
int tagId = 2;                          // 换成第 35 章查到的标签 ID

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 生成 encoding_aeskey，提交任务
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
// 和第 46 章不同的地方之一：请求体多一个 tagid
var resp = await http.PostAsJsonAsync($"export/taguser?access_token={appToken}", new { tagid = tagId, encoding_aeskey = aesKey });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;

// ② 每秒查一次，直到完成
JsonNode? result = null;
for (int i = 1; i <= 30; i++)
{
    await Task.Delay(1000);
    result = await http.GetFromJsonAsync<JsonNode>($"export/get_result?access_token={appToken}&jobid={jobId}");
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    int status = (int)result["status"]!;
    Console.WriteLine($"第 {i} 次查询：status = {status}");
    if (status == 2) break;
    if (status == 3) { Console.WriteLine("导出任务失败，重新提交一次"); return; }
}
if ((int)result!["status"]! != 2) { Console.WriteLine("30 秒内没有完成，稍后用同一个 jobid 再查"); return; }

// ③ AESKey = Base64 解码(encoding_aeskey + "=")，得到 32 字节；IV 是它的前 16 字节
byte[] key = Convert.FromBase64String(aesKey + "=");
byte[] iv = key[..16];
using var aes = Aes.Create();
aes.Key = key;

string tagName = "";
var users = new List<JsonNode>();
var parties = new List<int>();
foreach (var file in result["data_list"]!.AsArray())
{
    // ④ 下载密文。url 是完整网址，不需要 access_token
    byte[] cipher = await http.GetByteArrayAsync((string)file!["url"]!);

    // ⑤ 核对大小和 md5（都是按密文算的），对不上说明没下载完整
    string md5 = Convert.ToHexString(MD5.HashData(cipher));
    if (cipher.Length != (int)file["size"]! || !md5.Equals((string)file["md5"]!, StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine($"文件不完整：{cipher.Length} 字节，md5 {md5}，应为 {file["size"]} 字节，md5 {file["md5"]}");
        return;
    }

    // ⑥ 解密。数据补到了 32 字节的倍数，.NET 的 PKCS7 只认 16 字节以内的补位，所以用 None，补位自己去掉
    byte[] plain = aes.DecryptCbc(cipher, iv, PaddingMode.None);
    int pad = plain[^1];
    if (pad < 1 || pad > 32) { Console.WriteLine("解密结果不对，检查 encoding_aeskey"); return; }
    string json = Encoding.UTF8.GetString(plain, 0, plain.Length - pad);
    Console.WriteLine($"密文 {cipher.Length} 字节，去掉 {pad} 字节补位，明文：");
    Console.WriteLine(json);

    // ⑦ 和第 46 章不同的地方之二：文件里有 tagname、userlist、partylist 三项
    var data = JsonNode.Parse(json)!;
    tagName = (string)data["tagname"]!;
    foreach (var u in data["userlist"]!.AsArray())
        users.Add(u!);
    foreach (var p in data["partylist"]!.AsArray())
        parties.Add((int)p!);
}

// ⑧ userlist 是直接加进标签的人；partylist 只有部门 ID，部门里的人不会展开列出来
Console.WriteLine($"标签：{tagName}");
Console.WriteLine($"直接加入的成员 {users.Count} 人：");
foreach (var u in users)
    Console.WriteLine($"{u["userid"]}\t{(string?)u["name"] ?? "（没有返回姓名）"}");
Console.WriteLine($"加入的部门 {parties.Count} 个：{string.Join("、", parties)}");
