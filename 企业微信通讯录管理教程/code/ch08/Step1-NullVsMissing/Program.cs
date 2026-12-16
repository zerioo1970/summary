// Ch08Demo\Program.cs（第 1 步：匿名对象和 JsonObject 序列化出来有什么不同）
using System.Text.Json;
using System.Text.Json.Nodes;

// 假设这是从界面或表格里读到的：只填了职务，手机号没填
string newPosition = "销售主管";
string? newMobile = null;

// ① 匿名对象：属性在编译时就定死了，没填的 mobile 也会被发出去，值是 null
var anonymous = new { userid = "lisi", position = newPosition, mobile = newMobile };
Console.WriteLine($"匿名对象：{JsonSerializer.Serialize(anonymous, JsonSerializerOptions.Web)}");

// ② JsonObject：先放必填的 userid，其他字段有值才加进去
var body = new JsonObject { ["userid"] = "lisi" };
if (!string.IsNullOrEmpty(newPosition)) body["position"] = newPosition;
if (!string.IsNullOrEmpty(newMobile)) body["mobile"] = newMobile;
Console.WriteLine($"JsonObject：{body.ToJsonString()}");

// ③ JsonObject 里也可以明确放一个 null，结果和匿名对象一样，字段还在
var withNull = new JsonObject { ["userid"] = "lisi", ["mobile"] = null };
Console.WriteLine($"放了 null 的 JsonObject：{withNull.ToJsonString()}");
