// code/ch37/Ch37PoolDemo/Program.cs
using System;
using System.Configuration;
using System.Diagnostics;
using MySql.Data.MySqlClient;

namespace Ch37PoolDemo
{
    internal static class Program
    {
        private static void Main()
        {
            string baseConnectionString = ConfigurationManager
                .ConnectionStrings["InvoiceMySql"].ConnectionString;
            MySqlConnectionStringBuilder builder =
                new MySqlConnectionStringBuilder(baseConnectionString);
            builder.Pooling = true;
            builder.MinimumPoolSize = 0;
            builder.MaximumPoolSize = 2;
            builder.ConnectionTimeout = 1;
            builder.ConnectionReset = true;
            string smallPoolConnectionString = builder.ConnectionString;

            MySqlConnection.ClearAllPools();
            Console.WriteLine("开始 Threads_connected: {0}",
                ReadThreadsConnected(smallPoolConnectionString));

            // 故意不用 using：模拟两个请求借到连接后一直不归还。
            MySqlConnection leaked1 = new MySqlConnection(smallPoolConnectionString);
            MySqlConnection leaked2 = new MySqlConnection(smallPoolConnectionString);
            leaked1.Open();
            leaked2.Open();
            Console.WriteLine("借出两个连接后: {0}",
                ReadThreadsConnectedWithoutPool(baseConnectionString));

            Stopwatch stopwatch = Stopwatch.StartNew();
            try
            {
                using (MySqlConnection blocked =
                    new MySqlConnection(smallPoolConnectionString))
                {
                    blocked.Open();
                }
                Console.WriteLine("错误：第三个连接不应成功");
            }
            catch (MySqlException ex)
            {
                stopwatch.Stop();
                Console.WriteLine("第三个 Open 失败: Number={0}", ex.Number);
                Console.WriteLine("Message={0}", ex.Message);
                Console.WriteLine("等待约 {0:F1} 秒", stopwatch.Elapsed.TotalSeconds);
            }

            // 正确清理业务代码：Dispose 把两个逻辑连接归还池。
            leaked1.Dispose();
            leaked2.Dispose();
            using (MySqlConnection recovered =
                new MySqlConnection(smallPoolConnectionString))
            {
                recovered.Open();
                using (MySqlCommand cmd =
                    new MySqlCommand("SELECT CONNECTION_ID();", recovered))
                {
                    Console.WriteLine("归还后再次借用成功，连接 ID: {0}",
                        cmd.ExecuteScalar());
                }
            }

            // 仅用于测试/维护后的显式清理，不应在每个请求中调用。
            MySqlConnection.ClearAllPools();
            Console.WriteLine("ClearAllPools 后 Threads_connected: {0}",
                ReadThreadsConnectedWithoutPool(baseConnectionString));
        }

        private static long ReadThreadsConnected(string connectionString)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                return ReadStatus(conn, "Threads_connected");
            }
        }

        private static long ReadThreadsConnectedWithoutPool(string connectionString)
        {
            MySqlConnectionStringBuilder builder =
                new MySqlConnectionStringBuilder(connectionString);
            builder.Pooling = false;
            using (MySqlConnection conn = new MySqlConnection(builder.ConnectionString))
            {
                conn.Open();
                return ReadStatus(conn, "Threads_connected");
            }
        }

        private static long ReadStatus(MySqlConnection conn, string name)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SHOW GLOBAL STATUS LIKE @name;", conn))
            {
                cmd.Parameters.Add("@name", MySqlDbType.VarChar, 64).Value = name;
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new InvalidOperationException("找不到状态变量 " + name);
                    return Convert.ToInt64(reader.GetString(1));
                }
            }
        }
    }
}
