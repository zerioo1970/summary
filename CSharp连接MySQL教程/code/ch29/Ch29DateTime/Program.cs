// code/ch29/Ch29DateTime/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch29DateTime
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            PrintAtTimeZone("+00:00");
            PrintAtTimeZone("+08:00");
            ReadZeroDate("默认", "");
            ReadZeroDate("ConvertZeroDateTime", "ConvertZeroDateTime=true;");
            ReadZeroDate("AllowZeroDateTime", "AllowZeroDateTime=true;");
            CountHalfOpenRange(new DateTime(2026, 11, 1),
                new DateTime(2026, 11, 30));
        }

        static void PrintAtTimeZone(string timeZone)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            {
                conn.Open();
                using (MySqlCommand set = new MySqlCommand(
                    "SET SESSION time_zone = @zone", conn))
                {
                    set.Parameters.Add("@zone", MySqlDbType.VarChar, 6).Value = timeZone;
                    set.ExecuteNonQuery();
                }
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT datetime_value, timestamp_value " +
                    "FROM ch29_date_probe WHERE probe_id = 1", conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine("时区 {0}：DATETIME={1:yyyy-MM-dd HH:mm:ss}，" +
                        "TIMESTAMP={2:yyyy-MM-dd HH:mm:ss}", timeZone,
                        reader.GetDateTime(0), reader.GetDateTime(1));
                }
            }
        }

        static void ReadZeroDate(string title, string option)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr + option))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT date_value FROM ch29_date_probe WHERE probe_id = 2", conn))
            {
                conn.Open();
                try
                {
                    object value = cmd.ExecuteScalar();
                    Console.WriteLine("{0}：{1}，类型={2}", title, value,
                        value.GetType().FullName);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("{0}：{1}", title, ex.GetType().FullName);
                    Console.WriteLine("Message={0}", ex.Message);
                }
            }
        }

        static void CountHalfOpenRange(DateTime fromDate, DateTime toDate)
        {
            DateTime toExclusive = toDate.Date.AddDays(1);
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE invoice_date >= @fromDate " +
                "AND invoice_date < @toExclusive", conn))
            {
                cmd.Parameters.Add("@fromDate", MySqlDbType.Date).Value = fromDate.Date;
                cmd.Parameters.Add("@toExclusive", MySqlDbType.Date).Value = toExclusive;
                conn.Open();
                long count = Convert.ToInt64(cmd.ExecuteScalar());
                Console.WriteLine("半开区间 [{0:yyyy-MM-dd}, {1:yyyy-MM-dd})：{2} 行",
                    fromDate, toExclusive, count);
            }
        }
    }
}
