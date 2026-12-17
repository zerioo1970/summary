# 改坏 1：只看 errcode，不看 invaliduser 等字段（也不打印原始返回）
/^Console.WriteLine(\$"原始返回/d
/^int bad = 0;/,/^Console.WriteLine(\$"提交/d
s/^if ((int)result\["errcode"\]! != 0)/if ((int)result!["errcode"]! != 0)/
