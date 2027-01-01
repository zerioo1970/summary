// code/ch28/Ch28Utf8mb4/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch28Utf8mb4
{
    internal class Program
    {
        private const string BaseConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            PrintConnectionCharsets(BaseConnStr, "未写 CharSet");
            PrintConnectionCharsets(BaseConnStr + "CharSet=utf8mb4;", "明确 utf8mb4");

            using (MySqlConnection conn = new MySqlConnection(
                BaseConnStr + "CharSet=utf8mb4;"))
            {
                conn.Open();
                Execute(conn, "DELETE FROM ch28_charset_probe");
                TryInsert(conn, "latin_text", "中文");
                TryInsert(conn, "mb3_text", "中文");
                TryInsert(conn, "mb3_text", "发票😀");
                TryInsert(conn, "mb4_text", "发票😀");
                TryInsert(conn, "mb4_text", "???");
                PrintRows(conn);
                Execute(conn, "DELETE FROM ch28_charset_probe");
            }
        }

        static void PrintConnectionCharsets(string connectionString, string title)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT @@character_set_client, @@character_set_connection, " +
                "@@character_set_results", conn))
            {
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine("{0}：client={1}, connection={2}, results={3}",
                        title, Value(reader, 0), Value(reader, 1), Value(reader, 2));
                }
            }
        }

        static void TryInsert(MySqlConnection conn, string column, string value)
        {
            string[] allowed = { "latin_text", "mb3_text", "mb4_text" };
            if (Array.IndexOf(allowed, column) < 0)
                throw new ArgumentException("不允许的列名。", "column");

            using (MySqlCommand cmd = new MySqlCommand(
                "INSERT INTO ch28_charset_probe (" + column + ") VALUES (@value)", conn))
            {
                cmd.Parameters.Add("@value", MySqlDbType.VarChar, 40).Value = value;
                try
                {
                    cmd.ExecuteNonQuery();
                    Console.WriteLine("成功：{0} <- {1}", column, value);
                }
                catch (MySqlException ex)
                {
                    Console.WriteLine("失败：{0} <- {1}", column, value);
                    Console.WriteLine("Number={0}", ex.Number);
                    Console.WriteLine("Message={0}", ex.Message);
                }
            }
        }

        static void PrintRows(MySqlConnection conn)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT probe_id, latin_text, mb3_text, mb4_text " +
                "FROM ch28_charset_probe ORDER BY probe_id", conn))
            using (MySqlDataReader reader = cmd.ExecuteReader())
            {
                int rowNumber = 0;
                while (reader.Read())
                {
                    rowNumber++;
                    Console.WriteLine("行 {0}：{1} | {2} | {3}", rowNumber,
                        Text(reader, 1), Text(reader, 2), Text(reader, 3));
                }
            }
        }

        static string Value(MySqlDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? "NULL" : Convert.ToString(reader.GetValue(ordinal));
        }

        static string Text(MySqlDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? "NULL" : reader.GetString(ordinal);
        }

        static void Execute(MySqlConnection conn, string sql)
        {
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                cmd.ExecuteNonQuery();
        }
    }
}
