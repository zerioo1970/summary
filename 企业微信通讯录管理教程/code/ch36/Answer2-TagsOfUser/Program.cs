// Ch36Demo\Program.cs（练习 2 参考答案：查一个人在哪些标签里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // tag/list、tag/get、user/get 都用自建应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 第 14 章：读这个人所在的部门
string userId = "zhaoliu";
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
var myDepts = user["department"]!.AsArray().Select(d => (int)d!).ToList();

// ② 第 35 章：取全部标签
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={appToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

// ③ 逐个读标签，看这个人是直接在里面，还是他的部门在里面
Console.WriteLine($"{userId}（{user["name"]}），所在部门 {string.Join("、", myDepts)}");
int found = 0;
foreach (var t in list["taglist"]!.AsArray())
{
    int tagId = (int)t!["tagid"]!;
    var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={appToken}&tagid={tagId}");
    if ((int)tag!["errcode"]! != 0) { Console.WriteLine($"读标签 {tagId} 失败：{tag.ToJsonString()}"); continue; }

    bool isDirect = tag["userlist"]!.AsArray().Any(u => (string)u!["userid"]! == userId);
    var hitDepts = tag["partylist"]!.AsArray().Select(p => (int)p!).Intersect(myDepts).ToList();
    if (!isDirect && hitDepts.Count == 0) continue;

    found++;
    var how = new List<string>();
    if (isDirect) how.Add("直接加入");
    if (hitDepts.Count > 0) how.Add($"通过部门 {string.Join("、", hitDepts)}");
    Console.WriteLine($"  {t["tagname"]}（tagid={tagId}）：{string.Join("，", how)}");
}
Console.WriteLine($"共 {found} 个标签");
