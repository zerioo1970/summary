// Ch31Demo\Program.cs（第 2 步：试着删除有成员、有下级的部门和根部门，看哪些删不掉）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 删除部门用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 部门 4 里有赵六；部门 3 下面有部门 4；部门 1 是根部门
foreach (int id in new[] { 4, 3, 1 })
{
    var result = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={syncToken}&id={id}");
    int code = (int)result!["errcode"]!;
    string why = code switch
    {
        0 => "已删除",
        60005 => "部门下还有成员",
        60006 => "部门下还有子部门",
        60007 => "根部门不能删除",
        _ => (string)result["errmsg"]!
    };
    Console.WriteLine($"删除部门 {id}：errcode={code}，{why}");
}
