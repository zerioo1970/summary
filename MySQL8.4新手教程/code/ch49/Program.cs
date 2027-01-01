// MySQL8.4新手教程/code/ch49/Program.cs
using MySqlConnector;

var connectionString = Environment.GetEnvironmentVariable("MYSQL_CONNECTION_STRING")
    ?? "Server=127.0.0.1;Port=3306;Database=shop;User ID=shop_app;Password=App#2026;Pooling=true;Maximum Pool Size=20";

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

Console.WriteLine("一、参数化查询价格不低于 50000 的产品：");
await using (var query = new MySqlCommand(
    "SELECT id, name, price FROM product WHERE price >= @min_price ORDER BY id", connection))
{
    query.Parameters.Add("@min_price", MySqlDbType.Decimal).Value = 50000m;
    await using var reader = await query.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        Console.WriteLine($"{reader.GetInt32("id"),2} | {reader.GetString("name"),-12} | {reader.GetDecimal("price"),10:F2}");
    }
}

var attack = "%' OR 1=1 -- ";
var unsafeSql = $"SELECT COUNT(*) FROM product WHERE name LIKE '%{attack}%'";
await using (var unsafeCommand = new MySqlCommand(unsafeSql, connection))
{
    var unsafeCount = Convert.ToInt32(await unsafeCommand.ExecuteScalarAsync());
    Console.WriteLine($"二、字符串拼接攻击命中：{unsafeCount} 行");
}

await using (var safeCommand = new MySqlCommand(
    "SELECT COUNT(*) FROM product WHERE name LIKE CONCAT('%', @keyword, '%')", connection))
{
    safeCommand.Parameters.Add("@keyword", MySqlDbType.VarChar).Value = attack;
    var safeCount = Convert.ToInt32(await safeCommand.ExecuteScalarAsync());
    Console.WriteLine($"参数化查询相同输入命中：{safeCount} 行");
}

long newId;
await using (var insert = new MySqlCommand(
    "INSERT INTO app_contact(contact_name, remark) VALUES(@name, @remark)", connection))
{
    insert.Parameters.Add("@name", MySqlDbType.VarChar).Value = "参数练习联系人";
    string? remark = null;
    insert.Parameters.Add("@remark", MySqlDbType.VarChar).Value = (object?)remark ?? DBNull.Value;
    var affected = await insert.ExecuteNonQueryAsync();
    newId = insert.LastInsertedId;
    Console.WriteLine($"三、插入影响 {affected} 行，新 ID={newId}");
}

await using (var update = new MySqlCommand(
    "UPDATE app_contact SET remark=@remark WHERE contact_id=@id", connection))
{
    update.Parameters.Add("@remark", MySqlDbType.VarChar).Value = "已回访";
    update.Parameters.Add("@id", MySqlDbType.Int64).Value = newId;
    Console.WriteLine($"更新影响 {await update.ExecuteNonQueryAsync()} 行");
}

await using (var verify = new MySqlCommand(
    "SELECT contact_name, remark FROM app_contact WHERE contact_id=@id", connection))
{
    verify.Parameters.Add("@id", MySqlDbType.Int64).Value = newId;
    await using var reader = await verify.ExecuteReaderAsync();
    if (await reader.ReadAsync())
        Console.WriteLine($"读取：{reader.GetString(0)} / {(reader.IsDBNull(1) ? "NULL" : reader.GetString(1))}");
}

await using (var delete = new MySqlCommand(
    "DELETE FROM app_contact WHERE contact_id=@id", connection))
{
    delete.Parameters.Add("@id", MySqlDbType.Int64).Value = newId;
    Console.WriteLine($"删除影响 {await delete.ExecuteNonQueryAsync()} 行");
}
