// Ch43Demo\Program.cs（第 1 步：按官方模板的列名生成成员 CSV）
using System.Text;

// ① 要导入的人。实际工作中这份名单来自人事系统或 Excel（第 39 章）
var people = new[]
{
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),     // 新人
    (Name: "吴九", UserId: "wujiu", Mobile: "13900000007", Depts: new[] { 3, 4 }, Position: "销售员"),  // 新人，两个部门
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售主管"),    // 已有，职务变了
    (Name: "郑十", UserId: "zhengshi", Mobile: "13800000001", Depts: new[] { 2 }, Position: "销售员"), // 手机号和张三重复
};

// ② 表头用官方模板里的列名，一个字都不能差；只写要导入的列，没写的列企业微信不更新
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people)
{
    // 所在部门写部门 ID，多个部门用分号分隔（逗号已经用来分列了）
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
}

// ③ 带 BOM 的 UTF-8，和官方模板文件一样
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));

byte[] bytes = File.ReadAllBytes("members.csv");
Console.WriteLine($"已生成 {Path.GetFullPath("members.csv")}，{people.Length} 人，{bytes.Length} 字节");
Console.WriteLine($"文件开头 6 个字节：{BitConverter.ToString(bytes, 0, 6)}");
Console.WriteLine(File.ReadAllText("members.csv"));
