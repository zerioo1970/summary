# 改坏 1：部门名写成表里没有的「市场部」，并且去掉「没有接收人就不发」的检查
s/^string deptName = "销售部";/string deptName = "市场部";/
/^if (userIds.Count == 0)/d
