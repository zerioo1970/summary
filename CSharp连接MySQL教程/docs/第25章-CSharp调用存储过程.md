# 第 25 章 C# 调用存储过程

> 第五部分 存储过程

## 这一章学什么

本章用 MySql.Data 26.10.0 调用第 24 章的 `get_input_invoice_info`。学完能做到：

- 用 `CommandType.StoredProcedure` 指定过程调用。
- 给每个 `MySqlParameter` 明确设置类型、长度、方向和值。
- 把页面“全部票夹”转换为 `DBNull.Value`。
- 用 `MySqlDataAdapter.Fill` 把过程结果放进 DataTable。
- 理解参数名有没有 `@`、添加顺序和 `CheckParameters` 的实际关系。
- 根据实测错误区分过程不存在、缺参数、错参数名和没有 EXECUTE 权限。
- 从 Windows 登录名安全取得账号，不再写死 `Substring(4)`。

## 开始之前

- 执行第 24 章 `code/sql/03-create-get-input-invoice-info.sql`。
- 新建 .NET Framework 4.8 控制台项目 `Ch25StoredProcedure`，安装 MySql.Data 26.10.0。
- 本章程序先验证数据访问方法。`User.Identity.Name` 和 WebForm 控件留到第 32 章。
- 代码同时通过 net48 编译，并用同一驱动在 .NET 8 + MySQL 8.4.13 实测。

## 原理

### 25.1 CommandText 不再是一条 SELECT

![调用组成](images/ch25-01-调用组成.png)

*图 25-1 过程名、命令类型、参数和结果接收方式缺一不可*

普通查询把 SQL 放进 CommandText。调用过程时只写过程名：

```csharp
new MySqlCommand("get_input_invoice_info", conn)
```

并设置：

```csharp
cmd.CommandType = CommandType.StoredProcedure;
```

如果忘记 CommandType，ADO.NET 默认按文本命令处理，服务器会把 `get_input_invoice_info` 当作 SQL 文本，通常返回 1064。

### 25.2 参数的四项信息

本章每个参数明确给出：

- 名称：与 `CREATE PROCEDURE` 中的参数对应；
- `MySqlDbType`：VarChar 或 Byte；
- Size：字符串参数 30、50；
- Direction：三个都是 Input；
- Value：真正传入的 C# 值或 DBNull.Value。

Direction 虽然默认就是 Input，本章仍显式写出，为第 26 章 Output 做准备。不要用 `AddWithValue` 让驱动从临时值猜类型和长度。

### 25.3 C# null 和 SQL NULL 不是一个值

![全部票夹](images/ch25-03-全部票夹.png)

*图 25-2 C# 的“没选”必须转换成 ADO.NET 的 DBNull.Value*

`MySqlParameter.Value` 要表达 SQL NULL 时使用 `DBNull.Value`。C# `null` 表示没有给 Value 一个数据库值，不是可靠的 SQL NULL 表达。空字符串又是具体字符串。

本章把 `null` 或空下拉值转换为 DBNull：

```csharp
pFolder.Value = string.IsNullOrEmpty(folderName)
    ? (object)DBNull.Value
    : folderName;
```

如果业务允许票夹名为空字符串，应只把 C# null 当“全部”，不能顺便把空字符串合并。本练习库不允许空票夹名，因此可以这样处理。

### 25.4 参数名有没有 @

MySql.Data 26.10.0 实测，存储过程参数集合中下面两种都成功：

```csharp
"p_submit_by"
"@p_submit_by"
```

驱动会规范化前缀。本教程统一不写 `@`，因为过程定义中的名字就是 `p_submit_by`；普通文本 SQL 参数继续使用 `@submit`。一个项目只选一种规范，避免读者误以为两者是不同参数。

### 25.5 参数顺序和 CheckParameters

![参数检查](images/ch25-02-参数检查.png)

*图 25-3 默认参数检查会读服务器元数据并按定义核对名称*

MySql.Data 连接选项 `CheckParameters` 默认 true。实测把三个参数按“票夹、状态、员工”的反顺序加入，只要名称正确，调用仍成功。驱动读取过程元数据，按名称验证并按过程定义组织调用。

实测缺少 `p_folder_name`：

```text
System.ArgumentException: Parameter 'p_folder_name' not found in the collection.
```

把 `p_submit_by` 错写为 `p_submit` 也得到同类 ArgumentException。

设 `CheckParameters=false` 后，三个完全错误的参数名仍能调用成功，只要集合顺序和值恰好对应过程定义。此时名称检查失效，顺序变得关键。这不是性能调优的默认选择。关闭检查会让重命名、漏参数和顺序错误更晚暴露，除非经过测量且有完整测试，否则保留 true。

### 25.6 读取参数元数据需要什么权限

默认检查需要从服务器取得过程信息。只有 EXECUTE 的 app_invoice 在本章环境可以完成检查和调用，不需要为了 MySql.Data 额外授予 mysql 系统库 SELECT。

没有 EXECUTE 时，驱动在检查阶段实测报：

```text
MySqlException: Procedure or function 'get_input_invoice_info'
cannot be found ... Verify that user ... has enough privileges to execute
```

这个文字把“不存在”和“无权限”合并为一个提示。mysql 客户端直接 CALL 同一过程则实测返回 1370 `execute command denied`。所以不能只凭驱动的 “cannot be found” 就删除重建过程；管理员还要核对 SHOW GRANTS。

## 功能和目的

### 25.7 DataAdapter 为什么适合本章

过程返回 0 到多行，后续 GridView 需要整表绑定，因此使用 DataAdapter + DataTable。Fill 会在连接原本 Closed 时临时打开连接，完成后恢复 Closed；这与第 17 章一致。

若要流式处理大量行，应改用 ExecuteReader。若只返回一个计数，ExecuteScalar 更直接。

### 25.8 不在本章直接写 WebForm

用户原代码从 `User.Identity.Name` 取得登录名，并用固定 `Substring(4)` 去掉域名。固定 4 假设域名永远是三个字符加反斜杠，换成 `COMPANY\zhangsan` 就截错。

本章先提供可测试的 `GetAccountName`：找最后一个反斜杠；没有域前缀时保留原值；空身份直接报明确错误。第 32 章再把它接到 Page_Load、下拉框和 GridView，不提前混入页面生命周期。

## 方法

### 25.9 本章调用流程

1. 规范化登录账号。
2. 创建 Closed 的连接和 StoredProcedure 命令。
3. 按过程定义添加三个明确参数。
4. 把全部票夹转换为 DBNull.Value。
5. DataAdapter.Fill。
6. using 释放适配器、命令和连接。

### 25.10 实测矩阵

| 场景 | MySql.Data 26.10.0 实测 |
|---|---|
| 参数名无 @，定义顺序 | 成功，NULL 返回 7 行 |
| 参数名带 @，反顺序添加 | 成功，办公用品返回 3 行 |
| 少 `p_folder_name` | ArgumentException，参数不在集合 |
| `p_submit_by` 写成 `p_submit` | ArgumentException |
| 过程不存在 | MySqlException，cannot be found / verify privileges |
| CheckParameters=false，错名但顺序正确 | 成功，说明按位置绑定 |
| 撤销 EXECUTE，默认检查 | MySqlException，文字同不存在；直接 CALL 为 1370 |

这些结果针对本书版本基线。升级驱动后应重跑回归测试，不把报错原文当永久 API。

## 操作步骤

### 25.11 写完整程序

```csharp
// code/ch25/Ch25StoredProcedure/Program.cs
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace Ch25StoredProcedure
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            string submitBy = GetAccountName(@"COMPANY\zhangsan");
            DataTable table = GetInvoices(submitBy, 0, null);

            Console.WriteLine("账号：" + submitBy);
            Console.WriteLine("全部票夹，共 " + table.Rows.Count + " 行");
            foreach (DataRow row in table.Rows)
            {
                Console.WriteLine("{0} | {1:yyyy-MM-dd} | {2,8:F2} | {3}",
                    row["invoice_no"], row["invoice_date"],
                    row["amount"],
                    row.IsNull("folder_name") ? "（未分类）" : row["folder_name"]);
            }
        }

        static DataTable GetInvoices(
            string submitBy, byte applyStatus, string folderName)
        {
            DataTable table = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand(
                "get_input_invoice_info", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                MySqlParameter pSubmit = cmd.Parameters.Add(
                    "p_submit_by", MySqlDbType.VarChar, 30);
                pSubmit.Direction = ParameterDirection.Input;
                pSubmit.Value = submitBy;

                MySqlParameter pStatus = cmd.Parameters.Add(
                    "p_apply_status", MySqlDbType.Byte);
                pStatus.Direction = ParameterDirection.Input;
                pStatus.Value = applyStatus;

                MySqlParameter pFolder = cmd.Parameters.Add(
                    "p_folder_name", MySqlDbType.VarChar, 50);
                pFolder.Direction = ParameterDirection.Input;
                pFolder.Value = string.IsNullOrEmpty(folderName)
                    ? (object)DBNull.Value
                    : folderName;

                using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                    adapter.Fill(table);
            }
            return table;
        }

        static string GetAccountName(string identityName)
        {
            if (string.IsNullOrWhiteSpace(identityName))
                throw new InvalidOperationException("当前登录名为空。");

            int slash = identityName.LastIndexOf('\\');
            string account = slash >= 0
                ? identityName.Substring(slash + 1)
                : identityName;

            if (string.IsNullOrWhiteSpace(account))
                throw new InvalidOperationException("当前登录名中没有账号部分。");
            return account;
        }
    }
}
```

### 25.12 逐项看命令设置

`CommandText` 只写过程名。因为连接已经指定 `Database=invoice_demo`，不需要库名前缀；跨库调用可写 `invoice_demo.get_input_invoice_info`，同时仍需权限。

三个参数的名称来自数据库定义，不来自 SELECT 列名。`p_apply_status` 对应 TINYINT，本书状态只有 0/1，因此用 Byte 和 C# byte。

### 25.13 运行并核对输出

实测前几行：

```text
账号：zhangsan
全部票夹，共 7 行
25310010 | 2026-12-15 |    58.00 | 办公用品
25310007 | 2026-12-03 |   420.00 | （未分类）
25310006 | 2026-12-01 |   139.90 | 办公用品
```

完整输出按日期和 ID 倒序，共 7 行。未分类行证明 SQL NULL 能从过程进入 DataTable，并通过 `row.IsNull` 判断。

### 25.14 改成具体票夹

把：

```csharp
DataTable table = GetInvoices(submitBy, 0, null);
```

临时改为：

```csharp
DataTable table = GetInvoices(submitBy, 0, "办公用品");
```

应返回 3 行。测试后恢复 null，保留“全部”主路径。

### 25.15 验证带 @ 和反顺序

测试代码可先添加 `@p_folder_name`，再添加 `@p_apply_status`，最后添加 `@p_submit_by`。默认 CheckParameters=true 时实测成功。

正式代码仍按定义顺序书写。它让代码审查更容易，也能在以后因特殊原因关闭参数检查时降低错位风险。

### 25.16 故意改错：漏一个参数

注释掉 pFolder 的 Add、Direction 和 Value。运行得到：

```text
System.ArgumentException: Parameter 'p_folder_name' not found in the collection.
```

恢复完整参数。不要通过设置 CheckParameters=false 来掩盖漏参。

### 25.17 故意改错：过程名不存在

把命令文本改为 `get_input_invoice_infos`。实测抛 MySqlException，提示过程或函数找不到，并提醒检查执行权限。

排查顺序：确认 Database；执行 SHOW PROCEDURE STATUS 或管理员 SHOW CREATE；核对大小写和名称；再查 SHOW GRANTS。恢复正确名称。

### 25.18 验证 EXECUTE 权限

此实验会改权限，只允许管理员在练习环境执行，并在 finally 或同一脚本中恢复。撤销数据库级和过程级 EXECUTE 后：

- MySql.Data 默认参数检查报“cannot be found / verify privileges”；
- mysql 客户端 CALL 报 ERROR 1370；
- 恢复 GRANT 后程序再次返回 7 行。

不要给网站账号授予全局权限来省事。

### 25.19 GetAccountName 的边界

实测输入与结果：

| 输入 | 结果 |
|---|---|
| `COMPANY\zhangsan` | `zhangsan` |
| `zhangsan` | `zhangsan` |
| 空字符串 | 抛出“当前登录名为空” |
| `COMPANY\` | 抛出“没有账号部分” |

Windows 身份验证可能返回空字符串，不能静默把它当公共账号。WebForm 中应给用户友好提示并记录认证配置问题。

## ⚠ 常见问题

### 忘记设置 CommandType

**现象**：服务器报 1064，错误文字把过程名当 SQL。

**原因**：Command 默认是 Text，没有生成存储过程调用。

**处理步骤**：设置 `CommandType.StoredProcedure`；CommandText 只保留正确过程名；重试。

**怎样算处理好**：Fill 返回预期 DataTable。

**怎样预防**：把过程调用封装成方法，并为 CommandType 写测试或代码审查清单。

### Parameter not found in the collection

**现象**：ArgumentException 指出某个 p_ 参数不在集合。

**原因**：漏加、拼错名称，或数据库过程签名已改而程序未同步。

**处理步骤**：SHOW CREATE 核对参数；逐个对比名称；保留 CheckParameters=true；重新部署匹配版本。

**怎样算处理好**：三个参数都通过验证，NULL 和具体票夹均有正确结果。

**怎样预防**：数据库脚本与调用代码同次发布并做集成测试。

### Procedure cannot be found

**现象**：驱动说过程找不到，并提示核对权限。

**原因**：名称或库错误，也可能是账号没有 EXECUTE；该错误文字不能单独区分。

**处理步骤**：管理员 SHOW CREATE / SHOW GRANTS；用同账号直接 CALL；根据 1305 或 1370 继续处理。

**怎样算处理好**：定义存在、权限最小且程序调用成功。

**怎样预防**：部署验收同时检查对象版本和业务账号 CALL。

### “全部”票夹返回 0 行

**现象**：页面没选票夹，过程却无结果。

**原因**：传了空字符串，或没有把 C# 空值转换为 DBNull.Value。

**处理步骤**：断点查看 pFolder.Value；确认是 `DBNull.Value`；核对过程 NULL OR 条件。

**怎样算处理好**：初始数据返回 7 行并含未分类发票。

**怎样预防**：明确 UI 空值到 SQL NULL 的转换，并覆盖集成测试。

### Substring(4) 截错登录名

**现象**：数据库收到 `ANY\zhangsan` 的中间部分或空账号。

**原因**：代码假定域名前缀长度固定。

**处理步骤**：按最后一个反斜杠定位；允许无域格式；空身份明确失败；不要只改成另一个魔法数字。

**怎样算处理好**：域账号和纯账号测试都通过。

**怎样预防**：把身份名称解析封装并测试，页面不自行截字符串。

## 🎯 动手练习

**练习 1**：把状态改为 1，全部票夹查询。

验收标准：返回 1 行 25310004；参数仍明确为 Byte、Input。

**练习 2**：为 `GetAccountName` 增加四个边界测试，不依赖数据库。

验收标准：覆盖域账号、纯账号、空值和尾部反斜杠；不使用固定 Substring 起点。

## 📌 一句话总结

StoredProcedure 调用要同时写对过程名、CommandType 和完整参数元数据；保留默认参数检查，用 DBNull.Value 清楚表达 SQL NULL。

## 和 SqlClient 的对照

| 项 | SqlClient | MySql.Data | 要注意什么 |
|---|---|---|---|
| 命令类型 | `CommandType.StoredProcedure` | 相同 | 都不能忘 |
| 命令文本 | `dbo.GetInvoices` | `get_input_invoice_info` | 默认架构与当前库概念不同 |
| 参数名 | 常写 `@submit_by` | 本章统一 `p_submit_by` | MySql.Data 实测有无 @ 均可 |
| 类型 | `SqlDbType.VarChar` | `MySqlDbType.VarChar` | 长度都应明确 |
| SQL NULL | `DBNull.Value` | `DBNull.Value` | C# null 不等同 SQL NULL |
| 参数检查 | SQL Server 驱动行为不同 | `CheckParameters=true` 默认读取过程元数据 | 不要假定关闭后名称仍校验 |
| 整表结果 | `SqlDataAdapter.Fill` | `MySqlDataAdapter.Fill` | DataTable 用法相同 |

## 下一章

下一章创建带 OUT 参数和两个结果集的新过程，实测 ExecuteReader 关闭前后读取 OUT 的时机、NextResult，以及 DataSet.Fill 的多表命名。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->







































## 参考答案

**练习 1**

```csharp
DataTable table = GetInvoices(submitBy, 1, null);
```

输出应只有 25310004。不要把 byte 参数改成字符串 `"1"`。

**练习 2**

可在独立测试项目分别调用：

```csharp
GetAccountName(@"COMPANY\zhangsan"); // zhangsan
GetAccountName("zhangsan");          // zhangsan
GetAccountName("");                  // InvalidOperationException
GetAccountName("COMPANY\\");        // InvalidOperationException
```

正式单元测试应断言返回值和异常类型，而不只打印结果。
