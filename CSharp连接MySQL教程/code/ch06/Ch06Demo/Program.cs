// code/ch06/Ch06Demo/Program.cs
using System;
using System.Reflection;
using MySql.Data.MySqlClient;

namespace Ch06Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // MySqlConnection 这个类是从哪个 dll 加载的？用反射看它所在的程序集
            Assembly asm = typeof(MySqlConnection).Assembly;
            AssemblyName name = asm.GetName();

            Console.WriteLine("命名空间：" + typeof(MySqlConnection).Namespace);
            Console.WriteLine("程序集名：" + name.Name);
            Console.WriteLine("程序集版本：" + name.Version);

            // 文件版本和产品版本写在 dll 的「属性 → 详细信息」里
            AssemblyFileVersionAttribute fileVer = asm.GetCustomAttribute<AssemblyFileVersionAttribute>();
            AssemblyInformationalVersionAttribute infoVer = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            Console.WriteLine("文件版本：" + (fileVer == null ? "（没有）" : fileVer.Version));
            Console.WriteLine("产品版本：" + (infoVer == null ? "（没有）" : infoVer.InformationalVersion));
            Console.WriteLine("dll 位置：" + asm.Location);

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
