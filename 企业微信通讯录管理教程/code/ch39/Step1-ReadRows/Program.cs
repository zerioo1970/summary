// Ch39Demo\Program.cs（第 1 步：逐行读出员工.xlsx 的四列）
using ClosedXML.Excel;

string path = "员工.xlsx";   // 相对路径：dotnet run 时是项目文件夹，VS 里 Ctrl+F5 时是 bin\Debug\net10.0
Console.WriteLine($"读取 {Path.GetFullPath(path)}");

// ① 打开文件。XLWorkbook 用完要释放，using 保证程序结束前关掉文件
using var workbook = new XLWorkbook(path);

// ② 第一个工作表。编号从 1 开始，不是 0
var sheet = workbook.Worksheet(1);
Console.WriteLine($"工作表：{sheet.Name}");

// ③ RowsUsed() 只返回有内容的行；Skip(1) 跳过第一行标题
foreach (var row in sheet.RowsUsed().Skip(1))
{
    // ④ 按列号取值，列号也从 1 开始。GetString() 不管单元格是数字、文本还是空，都返回字符串
    string userId = row.Cell(1).GetString();
    string name = row.Cell(2).GetString();
    string mobile = row.Cell(3).GetString();
    string deptPath = row.Cell(4).GetString();
    Console.WriteLine($"第 {row.RowNumber()} 行：{userId} | {name} | {mobile} | {deptPath}");
}
