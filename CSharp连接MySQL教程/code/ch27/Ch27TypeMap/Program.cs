// code/ch27/Ch27TypeMap/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch27TypeMap
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            PrintTypes(ConnStr);
            ShowConversions(ConnStr);
            PrintTypes(ConnStr + "TreatTinyAsBoolean=false;");
        }

        static void PrintTypes(string connectionString)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT * FROM ch27_type_probe WHERE probe_id = 1", conn))
            {
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine("TreatTinyAsBoolean={0}",
                        new MySqlConnectionStringBuilder(connectionString)
                            .TreatTinyAsBoolean);
                    for (int i = 1; i < reader.FieldCount; i++)
                    {
                        object value = reader.GetValue(i);
                        string display = value is byte[]
                            ? BitConverter.ToString((byte[])value)
                            : Convert.ToString(value);
                        Console.WriteLine("{0,-12} {1,-14} {2}",
                            reader.GetName(i), value.GetType().FullName, display);
                    }
                }
            }
        }

        static void ShowConversions(string connectionString)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT uint_value, money_value, tiny_flag " +
                "FROM ch27_type_probe WHERE probe_id = 1", conn))
            {
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    object unsignedValue = reader["uint_value"];
                    try
                    {
                        int wrong = (int)unsignedValue;
                        Console.WriteLine(wrong);
                    }
                    catch (InvalidCastException ex)
                    {
                        Console.WriteLine("UInt32 强转 Int32：{0}", ex.GetType().Name);
                    }

                    uint right = reader.GetUInt32(reader.GetOrdinal("uint_value"));
                    decimal money = reader.GetDecimal(reader.GetOrdinal("money_value"));
                    bool flag = reader.GetBoolean(reader.GetOrdinal("tiny_flag"));
                    Console.WriteLine("正确读取：uint={0}，money={1:F2}，tiny_flag={2}",
                        right, money, flag);
                }
            }
        }
    }
}
