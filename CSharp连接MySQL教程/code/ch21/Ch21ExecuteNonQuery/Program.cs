// code/ch21/Ch21ExecuteNonQuery/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch21ExecuteNonQuery
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            Cleanup();
            try
            {
                long id;
                using (MySqlConnection conn = new MySqlConnection(ConnStr))
                {
                    conn.Open();
                    id = InsertOne(conn, "CH21-ONE");
                    TestSameValueUpdate(conn, id);
                    TestErrors(conn);
                    TestDelete(conn);
                    TestLoopInsert(conn);
                    TestMultiValueInsert(conn);
                    Console.WriteLine("临时数据数量：" + CountTemporary(conn));
                }
                TestUseAffectedRowsTrue(id);
            }
            finally
            {
                Cleanup();
                Console.WriteLine("清理后临时数据数量：" + CountTemporary());
            }
        }

        static long InsertOne(MySqlConnection conn, string invoiceNo)
        {
            const string sql =
                "INSERT INTO input_invoice " +
                "(invoice_no, invoice_date, amount, seller_name, submit_by) " +
                "VALUES (@no, @date, @amount, @seller, @submit)";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                AddInvoiceParameters(cmd, invoiceNo, 21.00m);
                int rows = cmd.ExecuteNonQuery();
                long id = cmd.LastInsertedId;
                using (MySqlCommand scalar = new MySqlCommand(
                    "SELECT LAST_INSERT_ID()", conn))
                {
                    long scalarId = Convert.ToInt64(scalar.ExecuteScalar());
                    Console.WriteLine("INSERT 影响行数：" + rows);
                    Console.WriteLine("两种自增 ID 相同：" + (id == scalarId));
                }
                return id;
            }
        }

        static void TestSameValueUpdate(MySqlConnection conn, long id)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "UPDATE input_invoice SET amount = amount WHERE invoice_id = @id", conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int64).Value = id;
                Console.WriteLine("默认 UseAffectedRows，同值 UPDATE：" +
                    cmd.ExecuteNonQuery());
            }
        }

        static void TestUseAffectedRowsTrue(long id)
        {
            using (MySqlConnection conn = new MySqlConnection(
                ConnStr + "UseAffectedRows=true;"))
            using (MySqlCommand cmd = new MySqlCommand(
                "UPDATE input_invoice SET amount = amount WHERE invoice_id = @id", conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int64).Value = id;
                conn.Open();
                Console.WriteLine("UseAffectedRows=true，同值 UPDATE：" +
                    cmd.ExecuteNonQuery());
            }
        }

        static void TestErrors(MySqlConnection conn)
        {
            try
            {
                InsertOne(conn, "25310001");
            }
            catch (MySqlException ex)
            {
                Console.WriteLine("重复发票号：Number=" + ex.Number);
            }

            try
            {
                InsertOne(conn, new string('X', 21));
            }
            catch (MySqlException ex)
            {
                Console.WriteLine("发票号过长：Number=" + ex.Number);
            }
        }

        static void TestDelete(MySqlConnection conn)
        {
            long id = InsertOne(conn, "CH21-DELETE");
            using (MySqlCommand cmd = new MySqlCommand(
                "DELETE FROM input_invoice WHERE invoice_id = @id", conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int64).Value = id;
                Console.WriteLine("DELETE 第一次影响行数：" + cmd.ExecuteNonQuery());
                Console.WriteLine("DELETE 第二次影响行数：" + cmd.ExecuteNonQuery());
            }
        }

        static void TestLoopInsert(MySqlConnection conn)
        {
            int total = 0;
            for (int i = 1; i <= 3; i++)
            {
                using (MySqlCommand cmd = new MySqlCommand(
                    "INSERT INTO input_invoice " +
                    "(invoice_no, invoice_date, amount, seller_name, submit_by) " +
                    "VALUES (@no, '2026-12-20', @amount, '第21章测试', 'zhangsan')", conn))
                {
                    cmd.Parameters.Add("@no", MySqlDbType.VarChar, 20).Value =
                        "CH21-LOOP-" + i;
                    cmd.Parameters.Add("@amount", MySqlDbType.Decimal).Value = i;
                    total += cmd.ExecuteNonQuery();
                }
            }
            Console.WriteLine("循环 INSERT 影响行数：" + total);
        }

        static void TestMultiValueInsert(MySqlConnection conn)
        {
            const string sql =
                "INSERT INTO input_invoice " +
                "(invoice_no, invoice_date, amount, seller_name, submit_by) VALUES " +
                "(@no1, '2026-12-21', 1, '第21章测试', 'zhangsan'), " +
                "(@no2, '2026-12-21', 2, '第21章测试', 'zhangsan'), " +
                "(@no3, '2026-12-21', 3, '第21章测试', 'zhangsan')";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@no1", MySqlDbType.VarChar, 20).Value = "CH21-MULTI-1";
                cmd.Parameters.Add("@no2", MySqlDbType.VarChar, 20).Value = "CH21-MULTI-2";
                cmd.Parameters.Add("@no3", MySqlDbType.VarChar, 20).Value = "CH21-MULTI-3";
                Console.WriteLine("多值 INSERT 影响行数：" + cmd.ExecuteNonQuery());
            }
        }

        static void AddInvoiceParameters(MySqlCommand cmd, string invoiceNo,
            decimal amount)
        {
            cmd.Parameters.Add("@no", MySqlDbType.VarChar, 20).Value = invoiceNo;
            cmd.Parameters.Add("@date", MySqlDbType.Date).Value = new DateTime(2026, 12, 20);
            cmd.Parameters.Add("@amount", MySqlDbType.Decimal).Value = amount;
            cmd.Parameters.Add("@seller", MySqlDbType.VarChar, 100).Value = "第21章测试";
            cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = "zhangsan";
        }

        static int CountTemporary(MySqlConnection openConnection = null)
        {
            bool ownsConnection = openConnection == null;
            MySqlConnection conn = openConnection ?? new MySqlConnection(ConnStr);
            try
            {
                if (ownsConnection) conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice WHERE invoice_no LIKE 'CH21-%'", conn))
                    return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally
            {
                if (ownsConnection) conn.Dispose();
            }
        }

        static void Cleanup()
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand(
                "DELETE FROM input_invoice WHERE invoice_no LIKE 'CH21-%'", conn))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
