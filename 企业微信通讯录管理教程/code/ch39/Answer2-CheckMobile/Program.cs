// Ch39Demo\Program.cs（练习 2 参考答案：找出手机号不是 11 位数字的行）
using ClosedXML.Excel;

using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);

int total = 0, bad = 0;
foreach (var row in sheet.RowsUsed().Skip(1))
{
    total++;
    string name = row.Cell(2).GetString().Trim();
    var cell = row.Cell(3);
    string mobile = cell.GetString().Trim();

    // 空的手机号单独说，不算格式错（第 40 章里，已有的人不填手机号表示不改）
    if (mobile == "")
        Console.WriteLine($"第 {row.RowNumber()} 行 {name}：手机号为空");
    else if (mobile.Length != 11 || !mobile.All(char.IsAsciiDigit))
    {
        bad++;
        Console.WriteLine($"第 {row.RowNumber()} 行 {name}：手机号「{mobile}」不是 11 位数字（单元格类型 {cell.DataType}）");
    }
}
Console.WriteLine($"共 {total} 行，手机号格式不对的 {bad} 行");
