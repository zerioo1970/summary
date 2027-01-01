// code/ch14/Ch14ErrorLab/Program.cs
using System;
using System.Diagnostics;
using MySql.Data.MySqlClient;

namespace Ch14ErrorLab
{
    internal class Program
    {
        private const string Good =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            TryOpen("禁止取 RSA 公钥", Good.Replace(
                "SslMode=Preferred", "SslMode=Disabled"));
            TryOpen("正确设置", Good);
            TryOpen("端口错误", Good.Replace("Port=3306", "Port=3307"));
            TryOpen("地址不响应（连接超时 2 秒）",
                Good.Replace("Server=192.168.1.60", "Server=192.0.2.1") +
                "Connection Timeout=2;");
            TryOpen("密码错误", Good.Replace("Inv#App2027", "wrong-password"));
            TryOpen("无权访问的库", Good.Replace(
                "Database=invoice_demo", "Database=mysql"));
            TryOpen("严格验证服务器证书", Good.Replace(
                "SslMode=Preferred", "SslMode=VerifyFull"));

            Console.WriteLine();
            Console.WriteLine("命令超时");
            Stopwatch commandWatch = Stopwatch.StartNew();
            try
            {
                using (MySqlConnection conn = new MySqlConnection(Good))
                {
                    conn.Open();
                    using (MySqlCommand cmd = new MySqlCommand(
                        "SELECT SLEEP(3)", conn))
                    {
                        cmd.CommandTimeout = 1;
                        cmd.ExecuteScalar();
                    }
                }
            }
            catch (MySqlException ex)
            {
                PrintMySqlException(ex);
            }
            finally
            {
                commandWatch.Stop();
                Console.WriteLine("耗时：" +
                    commandWatch.Elapsed.TotalSeconds.ToString("0.00") + " 秒");
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static void TryOpen(string title, string connStr)
        {
            Console.WriteLine();
            Console.WriteLine(title);
            Stopwatch watch = Stopwatch.StartNew();
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    Console.WriteLine("结果：连接成功");
                }
            }
            catch (MySqlException ex)
            {
                PrintMySqlException(ex);
            }
            catch (Exception ex)
            {
                Console.WriteLine("类型：" + ex.GetType().Name);
                Console.WriteLine("消息：" + ex.Message);
            }
            finally
            {
                watch.Stop();
                Console.WriteLine("耗时：" +
                    watch.Elapsed.TotalSeconds.ToString("0.00") + " 秒");
            }
        }

        static void PrintMySqlException(MySqlException ex)
        {
            Console.WriteLine("类型：" + ex.GetType().Name);
            Console.WriteLine("Number：" + ex.Number);
            Console.WriteLine("消息：" + ex.Message);
            Exception inner = ex.InnerException;
            int level = 1;
            while (inner != null && level <= 4)
            {
                Console.WriteLine("内部异常 " + level + "：" +
                    inner.GetType().Name + "：" + inner.Message);
                inner = inner.InnerException;
                level++;
            }
        }
    }
}
