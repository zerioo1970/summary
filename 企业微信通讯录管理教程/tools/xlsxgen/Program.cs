// 生成第 39–41 章用到的示例 Excel 文件（只给编写教程的人用，不进正文）。
// 用法：在本目录 dotnet run -- <教程根目录>
// 手机号：写成 long 是「数字」单元格（在 Excel 里直接敲数字就是这样），写成 string 是「文本」单元格（Excel 里先输入 ' 再输数字）。
using ClosedXML.Excel;

string root = args.Length > 0 ? args[0] : "../..";
string[] header = { "员工ID", "姓名", "手机号", "部门名称" };

void Save(string path, object?[][] rows, Action<IXLWorksheet>? extra = null)
{
    using var wb = new XLWorkbook();
    var ws = wb.AddWorksheet("Sheet1");
    for (int c = 0; c < 4; c++) ws.Cell(1, c + 1).Value = header[c];
    for (int r = 0; r < rows.Length; r++)
        for (int c = 0; c < 4; c++)
        {
            var v = rows[r][c];
            var cell = ws.Cell(r + 2, c + 1);
            if (v is long n) cell.Value = n;
            else if (v is string s) cell.Value = s;
            // null：空单元格，什么都不写
        }
    ws.Row(1).Style.Font.Bold = true;
    extra?.Invoke(ws);
    ws.Columns().AdjustToContents();
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    wb.SaveAs(path);
    Console.WriteLine("saved " + path);
}

// 第 39 章读取示例，也是第 40 章的「正常」文件
var normal = new object?[][]
{
    new object?[] { "zhangsan", "张三", 13800000001L, "示例科技有限公司/销售部" },
    new object?[] { "lisi", "李四", 13900000002L, "示例科技有限公司/销售部" },
    new object?[] { "wangwu", "王五", "13800000003", "华东区" },
    new object?[] { "zhaoliu", "赵六", 13800000004L, "华东区/销售部" },
    new object?[] { "sunqi", "孙七", null, "示例科技有限公司" },
    new object?[] { "zhouba", "周八", 13900000006L, "华东区/销售部" },
};
Save($"{root}/code/ch39/员工.xlsx", normal);
Save($"{root}/code/ch40/员工.xlsx", normal);

// 第 39 章练习：手机号写错的几种样子
Save($"{root}/code/ch39/员工-手机号有错.xlsx", new object?[][]
{
    new object?[] { "zhangsan", "张三", 13800000001L, "示例科技有限公司/销售部" },
    new object?[] { "lisi", "李四", 1380000000L, "示例科技有限公司/销售部" },
    new object?[] { "wangwu", "王五", "138 0000 0003", "华东区" },
    new object?[] { "zhaoliu", "赵六", " 13800000004 ", "华东区/销售部" },
});

// 第 39 章练习：有人把「姓名」和「员工ID」两列调换了位置
using (var wb = new XLWorkbook())
{
    var ws = wb.AddWorksheet("Sheet1");
    string[] h = { "姓名", "员工ID", "手机号", "部门名称" };
    for (int c = 0; c < 4; c++) ws.Cell(1, c + 1).Value = h[c];
    ws.Cell(2, 1).Value = "张三"; ws.Cell(2, 2).Value = "zhangsan"; ws.Cell(2, 3).Value = 13800000001L; ws.Cell(2, 4).Value = "华东区";
    wb.SaveAs($"{root}/code/ch39/员工-列顺序错.xlsx");
    Console.WriteLine("saved 员工-列顺序错.xlsx");
}

Save($"{root}/code/ch40/员工-重名.xlsx", new object?[][]
{
    new object?[] { "lisi", "李四", 13800000002L, "示例科技有限公司/销售部" },
    new object?[] { "zhaoliu", "赵六", 13800000004L, "销售部" },
    new object?[] { "wangwu", "王五", 13800000003L, "华东区" },
});

Save($"{root}/code/ch40/员工-新部门.xlsx", new object?[][]
{
    new object?[] { "zhouba", "周八", 13900000006L, "华东区/客服部" },
    new object?[] { "wujiu", "吴九", 13900000009L, "华南区/销售部/一组" },
    new object?[] { "zhengshi", "郑十", 13900000010L, "华南区/销售部" },
});

Save($"{root}/code/ch40/员工-手机号重复.xlsx", new object?[][]
{
    new object?[] { "zhouba", "周八", 13800000002L, "华东区" },
    new object?[] { "wangwu", "王五", 13800000004L, "华东区" },
    new object?[] { "zhangsan", "张三", 13900000001L, "示例科技有限公司/销售部" },
});

// 空行：第 3 行整行空；第 4 行没有员工ID；第 5 行员工ID重复（大小写不同）；第 6 行部门名称为空；
// 下面还有 20 行只设了底色、没有内容（很多人习惯先把一大片格子设好格式）
Save($"{root}/code/ch40/员工-空行.xlsx", new object?[][]
{
    new object?[] { "lisi", "李四", 13800000002L, "示例科技有限公司/销售部" },
    new object?[] { null, null, null, null },
    new object?[] { null, "某某", 13900000099L, "华东区" },
    new object?[] { "LiSi", "李四", 13800000002L, "华东区/销售部" },
    new object?[] { "zhouba", "周八", 13900000006L, null },
}, ws => ws.Range("A8:D27").Style.Fill.BackgroundColor = XLColor.LightYellow);

// 第 40 章练习：一个人多个部门，用分号隔开
Save($"{root}/code/ch40/员工-多部门.xlsx", new object?[][]
{
    new object?[] { "zhangsan", "张三", 13800000001L, "示例科技有限公司;示例科技有限公司/销售部" },
    new object?[] { "zhaoliu", "赵六", 13800000004L, "华东区; 华东区/销售部" },
    new object?[] { "zhouba", "周八", 13900000006L, "示例科技有限公司/销售部;华东区/销售部" },
});

// 第 41 章：在职名单。张三（管理员）、李四、孙七不在表格里；赵六的账号写成了大写开头
Save($"{root}/code/ch41/员工-在职.xlsx", new object?[][]
{
    new object?[] { "wangwu", "王五", 13800000003L, "华东区" },
    new object?[] { "ZhaoLiu", "赵六", 13800000004L, "华东区/销售部" },
    new object?[] { "zhouba", "周八", 13900000006L, "华东区/销售部" },
});
