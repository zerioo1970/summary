// MySQL8.4新手教程/code/ch50/Program.cs
using System.Data;
using MySqlConnector;

var connectionString = Environment.GetEnvironmentVariable("MYSQL_CONNECTION_STRING")
    ?? "Server=127.0.0.1;Port=3306;Database=shop;User ID=order_app;Password=Order#2026;Pooling=true;Maximum Pool Size=20";

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

var initialStock = await GetStockAsync(connection, 1);
Console.WriteLine($"初始库存：{initialStock}");

var directOrderId = await PlaceOrderAsync(
    connection, $"CS{DateTime.UtcNow:MMddHHmmss}", 1, 2);
var stockAfterCommit = await GetStockAsync(connection, 1);
Console.WriteLine($"提交成功：订单 {directOrderId}，库存 {initialStock} -> {stockAfterCommit}");

try
{
    await PlaceOrderAsync(
        connection, $"RB{DateTime.UtcNow:MMddHHmmss}", 1, 999_999);
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"回滚成功：{ex.Message}");
}
var stockAfterRollback = await GetStockAsync(connection, 1);
Console.WriteLine($"回滚后库存仍为：{stockAfterRollback}");

await using var procedure = new MySqlCommand("p_place_order_app", connection)
{
    CommandType = CommandType.StoredProcedure
};
procedure.Parameters.Add("p_order_no", MySqlDbType.VarChar).Value =
    $"SP{DateTime.UtcNow:MMddHHmmss}";
procedure.Parameters.Add("p_product_id", MySqlDbType.UInt32).Value = 1;
procedure.Parameters.Add("p_quantity", MySqlDbType.Int32).Value = 1;
var output = procedure.Parameters.Add("p_order_id", MySqlDbType.Int64);
output.Direction = ParameterDirection.Output;
await procedure.ExecuteNonQueryAsync();
Console.WriteLine($"存储过程订单：{Convert.ToInt64(output.Value)}");
Console.WriteLine($"最终库存：{await GetStockAsync(connection, 1)}");

static async Task<int> GetStockAsync(MySqlConnection connection, int productId)
{
    await using var command = new MySqlCommand(
        "SELECT stock FROM product WHERE id=@id", connection);
    command.Parameters.Add("@id", MySqlDbType.Int32).Value = productId;
    return Convert.ToInt32(await command.ExecuteScalarAsync());
}

static async Task<long> PlaceOrderAsync(
    MySqlConnection connection,
    string orderNo,
    int productId,
    int quantity)
{
    await using var transaction = await connection.BeginTransactionAsync();
    try
    {
        await using var query = new MySqlCommand(
            "SELECT stock,price FROM product WHERE id=@id FOR UPDATE",
            connection, transaction);
        query.Parameters.Add("@id", MySqlDbType.Int32).Value = productId;
        int stock;
        decimal price;
        await using (var reader = await query.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync())
                throw new InvalidOperationException("产品不存在");
            stock = reader.GetInt32(0);
            price = reader.GetDecimal(1);
        }
        if (stock < quantity)
            throw new InvalidOperationException($"库存不足：现有 {stock}，需要 {quantity}");

        await using var update = new MySqlCommand(
            "UPDATE product SET stock=stock-@quantity WHERE id=@id",
            connection, transaction);
        update.Parameters.Add("@quantity", MySqlDbType.Int32).Value = quantity;
        update.Parameters.Add("@id", MySqlDbType.Int32).Value = productId;
        await update.ExecuteNonQueryAsync();

        await using var order = new MySqlCommand(
            "INSERT INTO orders(order_no,customer_id,employee_id,order_time,status,amount,need_invoice,remark) " +
            "VALUES(@order_no,1,1,NOW(),0,@amount,0,'C# 事务演示')",
            connection, transaction);
        order.Parameters.Add("@order_no", MySqlDbType.VarChar).Value = orderNo;
        order.Parameters.Add("@amount", MySqlDbType.Decimal).Value = price * quantity;
        await order.ExecuteNonQueryAsync();
        var orderId = order.LastInsertedId;

        await using var item = new MySqlCommand(
            "INSERT INTO order_item(order_id,product_id,quantity,price) " +
            "VALUES(@order_id,@product_id,@quantity,@price)",
            connection, transaction);
        item.Parameters.Add("@order_id", MySqlDbType.Int64).Value = orderId;
        item.Parameters.Add("@product_id", MySqlDbType.Int32).Value = productId;
        item.Parameters.Add("@quantity", MySqlDbType.Int32).Value = quantity;
        item.Parameters.Add("@price", MySqlDbType.Decimal).Value = price;
        await item.ExecuteNonQueryAsync();

        await transaction.CommitAsync();
        return orderId;
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
