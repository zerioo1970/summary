// Ch05Demo\Program.cs（第 1 步：看看匿名对象变成的 JSON。这一步不发请求，不用 token）
using System.Text.Json;

// 匿名对象：new { … } 不写类名，编译器自动生成一个只读的类。属性名就是 JSON 的字段名
var body = new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },   // C# 数组变成 JSON 数组
};

// JsonSerializerOptions.Web 是 PostAsJsonAsync 默认用的设置，打印出来的就是会发出去的内容
string json = JsonSerializer.Serialize(body, JsonSerializerOptions.Web);
Console.WriteLine(json);

// 再看一个带数字和 bool 的例子：数字和 true/false 不带引号
var body2 = new { chatid = "proj2026", safe = 0, debug = false };
Console.WriteLine(JsonSerializer.Serialize(body2, JsonSerializerOptions.Web));
