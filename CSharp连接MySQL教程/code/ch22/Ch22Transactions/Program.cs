// code/ch22/Ch22Transactions/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch22Transactions
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";
        private const string PurposePrefix = "CH22-";

        static void Main(string[] args)
        {
            Cleanup();
            try
            {
                TestRollbackAfterSecondStepFails(1);
                TestCommit(1);
                TestLockWaitTimeout(2);
            }
            finally
            {
                Cleanup();
                PrintState("清理后", 1);
            }
        }

        static void TestRollbackAfterSecondStepFails(int invoiceId)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            {
                conn.Open();
                using (MySqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        UpdateStatus(conn, tx, invoiceId);
                        InsertLog(conn, tx, invoiceId,
                            PurposePrefix + new string('X', 100));
                        tx.Commit();
                    }
                    catch (MySqlException ex)
                    {
                        Console.WriteLine("第二步失败：Number=" + ex.Number);
                        tx.Rollback();
                        Console.WriteLine("已执行 Rollback");
                    }
                }
            }
            PrintState("失败回滚后", invoiceId);
        }

        static void TestCommit(int invoiceId)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            {
                conn.Open();
                using (MySqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        int updated = UpdateStatus(conn, tx, invoiceId);
                        if (updated != 1)
                            throw new InvalidOperationException("发票已被处理或不存在");
                        InsertLog(conn, tx, invoiceId, PurposePrefix + "COMMIT");
                        tx.Commit();
                        Console.WriteLine("已执行 Commit");
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
            PrintState("成功提交后", invoiceId);
        }

        static int UpdateStatus(MySqlConnection conn, MySqlTransaction tx,
            int invoiceId)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "UPDATE input_invoice SET apply_status=1 " +
                "WHERE invoice_id=@id AND apply_status=0", conn, tx))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = invoiceId;
                return cmd.ExecuteNonQuery();
            }
        }

        static void InsertLog(MySqlConnection conn, MySqlTransaction tx,
            int invoiceId, string purpose)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "INSERT INTO invoice_use_log (invoice_id, used_by, purpose) " +
                "VALUES (@id, @user, @purpose)", conn, tx))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = invoiceId;
                cmd.Parameters.Add("@user", MySqlDbType.VarChar, 30).Value = "zhangsan";
                cmd.Parameters.Add("@purpose", MySqlDbType.VarChar, 104).Value = purpose;
                cmd.ExecuteNonQuery();
            }
        }

        static void TestLockWaitTimeout(int invoiceId)
        {
            using (MySqlConnection conn1 = new MySqlConnection(ConnStr))
            using (MySqlConnection conn2 = new MySqlConnection(ConnStr))
            {
                conn1.Open();
                conn2.Open();
                using (MySqlCommand timeout = new MySqlCommand(
                    "SET SESSION innodb_lock_wait_timeout=1", conn2))
                    timeout.ExecuteNonQuery();

                using (MySqlTransaction tx1 = conn1.BeginTransaction())
                using (MySqlTransaction tx2 = conn2.BeginTransaction())
                {
                    try
                    {
                        using (MySqlCommand hold = new MySqlCommand(
                            "UPDATE input_invoice SET remark=remark WHERE invoice_id=@id",
                            conn1, tx1))
                        {
                            hold.Parameters.Add("@id", MySqlDbType.Int32).Value = invoiceId;
                            hold.ExecuteNonQuery();
                        }
                        try
                        {
                            using (MySqlCommand blocked = new MySqlCommand(
                                "UPDATE input_invoice SET remark='CH22-LOCK' " +
                                "WHERE invoice_id=@id", conn2, tx2))
                            {
                                blocked.Parameters.Add("@id", MySqlDbType.Int32).Value = invoiceId;
                                blocked.ExecuteNonQuery();
                            }
                        }
                        catch (MySqlException ex)
                        {
                            Console.WriteLine("锁等待失败：Number=" + ex.Number);
                            tx2.Rollback();
                        }
                    }
                    finally
                    {
                        tx1.Rollback();
                    }
                }
            }
        }

        static void PrintState(string title, int invoiceId)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT i.apply_status, " +
                "(SELECT COUNT(*) FROM invoice_use_log l " +
                " WHERE l.invoice_id=i.invoice_id AND l.purpose LIKE 'CH22-%') " +
                "FROM input_invoice i WHERE i.invoice_id=@id", conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = invoiceId;
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine(title + "：status=" + reader.GetByte(0) +
                        "，log=" + reader.GetInt64(1));
                }
            }
        }

        static void Cleanup()
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            {
                conn.Open();
                using (MySqlCommand delete = new MySqlCommand(
                    "DELETE FROM invoice_use_log WHERE purpose LIKE 'CH22-%'", conn))
                    delete.ExecuteNonQuery();
                using (MySqlCommand reset = new MySqlCommand(
                    "UPDATE input_invoice SET apply_status=0 WHERE invoice_id=1", conn))
                    reset.ExecuteNonQuery();
            }
        }
    }
}
