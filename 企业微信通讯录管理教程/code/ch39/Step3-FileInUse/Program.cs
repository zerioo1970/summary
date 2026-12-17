// Ch39Demo\Program.cs（第 3 步：文件找不到、文件被 Excel 占用时给出看得懂的提示）
using ClosedXML.Excel;

string path = "员工.xlsx";

try
{
    using var workbook = new XLWorkbook(path);
    var sheet = workbook.Worksheet(1);
    Console.WriteLine($"打开成功，共 {sheet.RowsUsed().Count() - 1} 行数据（不含标题行）");
}
// FileNotFoundException 是 IOException 的子类，要写在前面，否则会被下面的 catch 先接住
catch (FileNotFoundException)
{
    Console.WriteLine($"找不到文件：{Path.GetFullPath(path)}");
}
// 文件正被 Excel 打开时，Windows 不让别的程序再打开它（文件被锁定）
catch (IOException ex)
{
    Console.WriteLine("打不开文件，可能正在 Excel 里打开着。关掉 Excel 再运行一次。");
    Console.WriteLine($"原始错误：{ex.Message}");
}
