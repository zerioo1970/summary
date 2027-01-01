// code/ch13/Ch13Demo/Program.cs
using System;
using System.Diagnostics;
using System.Threading;
using MySql.Data.MySqlClient;

namespace Ch13Demo
{
    internal class Program
    {
        private const string BaseConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;SslMode=Preferred;";

        static void Main(string[] args)
        {
            MySqlConnection.ClearAllPools();

            Console.WriteLine("一、using 在异常时也会关闭连接");
            try
            {
                using (MySqlConnection conn = new MySqlConnection(BaseConnStr))
                {
                    conn.Open();
                    Console.WriteLine("using 内状态：" + conn.State);
                    throw new InvalidOperationException("故意制造的测试异常");
                }
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine("捕获异常：" + ex.Message);
            }

            Console.WriteLine();
            Console.WriteLine("二、连续打开 10 次");
            MySqlConnection.ClearAllPools();
            for (int i = 1; i <= 10; i++)
            {
                Stopwatch watch = Stopwatch.StartNew();
                using (MySqlConnection conn = new MySqlConnection(BaseConnStr))
                {
                    conn.Open();
                    watch.Stop();
                    Console.WriteLine("第 " + i + " 次：" +
                        GetConnectionId(conn) + "，" +
                        watch.Elapsed.TotalMilliseconds.ToString("0.00") + " ms");
                }
            }

            Console.WriteLine();
            Console.WriteLine("三、关闭三个逻辑连接后，物理连接仍在池中");
            MySqlConnection[] held = new MySqlConnection[3];
            for (int i = 0; i < held.Length; i++)
            {
                held[i] = new MySqlConnection(BaseConnStr);
                held[i].Open();
                Console.WriteLine("同时打开的连接 ID：" + GetConnectionId(held[i]));
            }
            for (int i = 0; i < held.Length; i++)
            {
                held[i].Close();
                held[i].Dispose();
            }
            if (args.Length > 0 && args[0] == "--hold")
            {
                Console.WriteLine("暂停 8 秒，供管理员执行 SHOW PROCESSLIST...");
                Thread.Sleep(8000);
            }
            using (MySqlConnection observer = new MySqlConnection(BaseConnStr))
            {
                observer.Open();
                Console.WriteLine("Close 后 Threads_connected：" +
                    GetThreadsConnected(observer));
                Console.WriteLine("再次 Open 取到连接 ID：" +
                    GetConnectionId(observer));
                MySqlConnection.ClearPool(observer);
                Thread.Sleep(200);
                Console.WriteLine("ClearPool 后 Threads_connected：" +
                    GetThreadsConnected(observer));
            }

            Console.WriteLine();
            Console.WriteLine("四、不同连接字符串各有一个池");
            MySqlConnection.ClearAllPools();
            string connStrA = BaseConnStr + "Connection Timeout=5;";
            string connStrB = BaseConnStr + "Connection Timeout=6;";
            OpenAndClose(connStrA, "A");
            OpenAndClose(connStrB, "B");
            using (MySqlConnection conn = new MySqlConnection(connStrB))
            {
                conn.Open();
                Console.WriteLine("两个池建立后的 Threads_connected：" +
                    GetThreadsConnected(conn));
            }
            MySqlConnection.ClearAllPools();

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static long GetConnectionId(MySqlConnection conn)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT CONNECTION_ID()", conn))
            {
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        static long GetThreadsConnected(MySqlConnection conn)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT VARIABLE_VALUE FROM performance_schema.global_status " +
                "WHERE VARIABLE_NAME = 'Threads_connected'", conn))
            {
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        static void OpenAndClose(string connStr, string name)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                Console.WriteLine("池 " + name + " 的连接 ID：" +
                    GetConnectionId(conn));
            }
        }
    }
}
