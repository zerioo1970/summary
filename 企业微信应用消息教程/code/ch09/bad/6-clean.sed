s/string\[\] users = { "zhangsan", "lisi", "wangwu" };/string[] users = { "ZhangSan", "", "lisi", "zhangsan", " wangwu " };\
var clean = users.Where(u => !string.IsNullOrWhiteSpace(u))\
                 .Select(u => u.Trim())\
                 .Distinct(StringComparer.OrdinalIgnoreCase)\
                 .ToArray();\
if (clean.Length == 0) { Console.WriteLine("名单为空，不发送"); return; }/
s/string.Join("|", users)/string.Join("|", clean)/
