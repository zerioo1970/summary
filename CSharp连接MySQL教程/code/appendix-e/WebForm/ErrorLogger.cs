// code/appendix-e/WebForm/ErrorLogger.cs
using System;
using System.IO;
using System.Text;
using MySql.Data.MySqlClient;

namespace AppendixEWebForm
{
    public static class ErrorLogger
    {
        private static readonly object SyncRoot = new object();
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static void WriteMySql(string directory, string page,
            string correlationId, MySqlException exception)
        {
            if (exception == null) throw new ArgumentNullException("exception");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory,
                "mysql-errors-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
            string line = string.Format(
                "Time={0:o}\tPage={1}\tCorrelationId={2}\tNumber={3}\tMessage={4}",
                DateTimeOffset.Now, OneLine(page, 200), OneLine(correlationId, 64),
                exception.Number, OneLine(exception.Message, 2000));
            lock (SyncRoot)
                File.AppendAllText(path, line + Environment.NewLine, Utf8NoBom);
        }

        private static string OneLine(string value, int maxLength)
        {
            string result = (value ?? "").Replace("\r", "\\r")
                .Replace("\n", "\\n").Replace("\t", "\\t");
            return result.Length <= maxLength
                ? result : result.Substring(0, maxLength) + "…";
        }
    }
}
