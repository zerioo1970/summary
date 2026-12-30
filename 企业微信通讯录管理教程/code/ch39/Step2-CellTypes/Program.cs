// Ch39Demo\Program.cs（第 2 步：看清手机号这一列每个单元格里存的是什么）
using ClosedXML.Excel;

using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);

foreach (var row in sheet.RowsUsed().Skip(1))
{
    var cell = row.Cell(3);   // 第 3 列：手机号

    // DataType：单元格里存的值是什么类型（Number 数字、Text 文本、Blank 空……）
    // Value：原始值；GetString()：转成字符串；GetFormattedString()：按单元格格式显示的样子，和 Excel 里看到的一样
    Console.WriteLine($"第 {row.RowNumber()} 行 {row.Cell(2).GetString()}：DataType={cell.DataType}，"
        + $"Value={cell.Value}，GetString()=\"{cell.GetString()}\"，GetFormattedString()=\"{cell.GetFormattedString()}\"");
}

// 数字单元格里存的是 double，不是字符串
var first = sheet.Cell(2, 3);
if (first.DataType == XLDataType.Number)
    Console.WriteLine($"C2 的数字值：{first.GetDouble()}，转成 long：{(long)first.GetDouble()}");
