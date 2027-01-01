// 写作用测试：两个驱动的行为差异（用 root 建临时表）
using System;
using System.Data;
using MySql.Data.MySqlClient;
class P{
 static void Try(string name, Func<object> f){ try{ var v=f(); Console.WriteLine(name+" → "+(v==null?"null":v.GetType().Name+"（"+v+"）")); }catch(Exception e){ Console.WriteLine(name+" → "+e.GetType().Name+"："+e.Message); } }
 static void Main(){
  Console.WriteLine("驱动："+typeof(MySqlConnection).Assembly.GetName().Name);
  using(var c=new MySqlConnection("Server=192.168.1.60;Uid=root;Pwd=Root#2026;")){ c.Open();
   new MySqlCommand("CREATE DATABASE IF NOT EXISTS lab; SET SESSION sql_mode=''; DROP TABLE IF EXISTS lab.t; CREATE TABLE lab.t(d DATETIME, b TINYINT(1), g CHAR(36)); INSERT INTO lab.t VALUES('0000-00-00 00:00:00', 2, '3f2504e0-4f89-11d3-9a0c-0305e82c3301');"+
     "DROP PROCEDURE IF EXISTS lab.p; CREATE PROCEDURE lab.p(IN p_a INT, IN p_b VARCHAR(10)) SELECT p_a, p_b;",c).ExecuteNonQuery();
  }
  using(var c=new MySqlConnection("Server=192.168.1.60;Database=lab;Uid=root;Pwd=Root#2026;")){ c.Open();
   Try("读零日期 ExecuteScalar", ()=> new MySqlCommand("SELECT d FROM t",c).ExecuteScalar());
   Try("读零日期 reader.GetDateTime", ()=>{ using(var r=new MySqlCommand("SELECT d FROM t",c).ExecuteReader()){ r.Read(); return r.GetDateTime(0);} });
   Try("读零日期 DataTable Fill", ()=>{ var t=new DataTable(); new MySqlDataAdapter("SELECT d FROM t",c).Fill(t); return t.Rows[0][0]; });
   Try("tinyint(1) 值 2", ()=> new MySqlCommand("SELECT b FROM t",c).ExecuteScalar());
   Try("char(36)", ()=> new MySqlCommand("SELECT g FROM t",c).ExecuteScalar());
   Try("存储过程少一个参数", ()=>{ var cmd=new MySqlCommand("p",c){CommandType=CommandType.StoredProcedure}; cmd.Parameters.AddWithValue("p_a",1); return cmd.ExecuteScalar(); });
   Try("存储过程参数名写错", ()=>{ var cmd=new MySqlCommand("p",c){CommandType=CommandType.StoredProcedure}; cmd.Parameters.AddWithValue("p_a",1); cmd.Parameters.AddWithValue("p_x","a"); return cmd.ExecuteScalar(); });
   Try("存储过程参数带 @", ()=>{ var cmd=new MySqlCommand("p",c){CommandType=CommandType.StoredProcedure}; cmd.Parameters.AddWithValue("@p_a",1); cmd.Parameters.AddWithValue("@p_b","a"); return cmd.ExecuteScalar(); });
   Try("? 占位符", ()=>{ var cmd=new MySqlCommand("SELECT ?",c); cmd.Parameters.AddWithValue("p1",5); return cmd.ExecuteScalar(); });
   Try("@ 没定义的参数", ()=>{ var cmd=new MySqlCommand("SELECT @x",c); return cmd.ExecuteScalar(); });
  }
  using(var c=new MySqlConnection("Server=192.168.1.60;Database=lab;Uid=root;Pwd=Root#2026;Convert Zero Datetime=true;")){ c.Open();
   Try("Convert Zero Datetime=true 读零日期", ()=> new MySqlCommand("SELECT d FROM t",c).ExecuteScalar());
  }
  using(var c=new MySqlConnection("Server=192.168.1.60;Database=lab;Uid=root;Pwd=Root#2026;Allow Zero Datetime=true;")){ c.Open();
   Try("Allow Zero Datetime=true 读零日期", ()=> new MySqlCommand("SELECT d FROM t",c).ExecuteScalar());
  }
 }}
