// MySQL8.4新手教程/code/ch48/Program.cs
using MySqlConnector;

var connectionString = Environment.GetEnvironmentVariable("MYSQL_CONNECTION_STRING")
    ?? "Server=127.0.0.1;Port=3306;Database=shop;User ID=shop_reader;Password=Reader#2026;Pooling=true;Minimum Pool Size=0;Maximum Pool Size=20;Connection Timeout=5";

try
{
    await using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    Console.WriteLine($"连接状态：{connection.State}");

    await using var command = new MySqlCommand(
        "SELECT VERSION(), DATABASE(), CURRENT_USER()", connection);
    await using var reader = await command.ExecuteReaderAsync();
    if (await reader.ReadAsync())
    {
        Console.WriteLine($"MySQL 版本：{reader.GetString(0)}");
        Console.WriteLine($"当前数据库：{reader.GetString(1)}");
        Console.WriteLine($"匹配账号：{reader.GetString(2)}");
    }

    await reader.DisposeAsync();
    await using var scalarCommand = new MySqlCommand(
        "SELECT COUNT(*) FROM product", connection);
    var productCount = Convert.ToInt32(await scalarCommand.ExecuteScalarAsync());
    Console.WriteLine($"产品数量：{productCount}");
}
catch (MySqlException ex)
{
    Console.Error.WriteLine($"MySQL 错误 {ex.Number}：{ex.Message}");
    Environment.ExitCode = 1;
}
