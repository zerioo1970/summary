// code/ch11/Answer2/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch11Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            MySqlConnectionStringBuilder builder =
                new MySqlConnectionStringBuilder();

            Console.WriteLine("Port：" + builder.Port);
            Console.WriteLine("SslMode：" + builder.SslMode);
            Console.WriteLine("ConnectionTimeout：" + builder.ConnectionTimeout);
            Console.WriteLine("DefaultCommandTimeout：" + builder.DefaultCommandTimeout);
            Console.WriteLine("Pooling：" + builder.Pooling);
            Console.WriteLine("MaximumPoolSize：" + builder.MaximumPoolSize);
            Console.WriteLine("AllowPublicKeyRetrieval：" + builder.AllowPublicKeyRetrieval);
            Console.WriteLine("PersistSecurityInfo：" + builder.PersistSecurityInfo);

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
