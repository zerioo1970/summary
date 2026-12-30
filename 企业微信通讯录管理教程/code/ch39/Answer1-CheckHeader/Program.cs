// Ch39Demo\Program.cs（练习 1 参考答案：先核对标题行，列的顺序不对就不往下读）
using ClosedXML.Excel;

string[] expected = { "员工ID", "姓名", "手机号", "部门名称" };

using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);

// ① 第一行的前四格，去掉首尾空格后逐个和期望的列名比
var header = sheet.Row(1);
for (int col = 1; col <= expected.Length; col++)
{
    string actual = header.Cell(col).GetString().Trim();
    if (actual != expected[col - 1])
    {
        Console.WriteLine($"第 {col} 列的标题是「{actual}」，应该是「{expected[col - 1]}」。请按 员工ID、姓名、手机号、部门名称 的顺序排列");
        return;
    }
}
Console.WriteLine("标题行正确：" + string.Join("、", expected));

// ② 标题对了才读数据
int count = sheet.RowsUsed().Skip(1).Count();
Console.WriteLine($"共 {count} 行数据");
