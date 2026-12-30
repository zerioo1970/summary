// Ch06Demo\Program.cs（第 1 步：看看匿名对象变成的 JSON。这一步不发请求，不用 token）
using System.Text.Json;

// 匿名对象：new { … } 不写类名，编译器自动生成一个只读的类。属性名就是 JSON 的字段名
var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = 1000002,                                // C# 的 int 变成 JSON 的数字，不带引号
    text = new { content = "你的报销单已审批通过。" },  // 嵌套的匿名对象变成嵌套的 JSON 对象
};

// JsonSerializerOptions.Web 是 PostAsJsonAsync 默认用的设置，打印出来的就是默认会发出去的内容
Console.WriteLine(JsonSerializer.Serialize(body, JsonSerializerOptions.Web));

// 属性名的写法会不会影响字段名：Web 设置把属性名转成小驼峰（camelCase）
var names = new { ToUser = 1, MsgType = 2, enable_duplicate_check = 3, EnableDuplicateCheck = 4 };
Console.WriteLine(JsonSerializer.Serialize(names, JsonSerializerOptions.Web));
Console.WriteLine(JsonSerializer.Serialize(new { TOUSER = 1 }, JsonSerializerOptions.Web));   // 全大写单独试
