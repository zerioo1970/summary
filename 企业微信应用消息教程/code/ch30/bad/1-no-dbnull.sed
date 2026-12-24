# 改坏 1：读 ToUser、ToParty 时没处理 NULL，直接强转成 string
s#string toUser = n\["ToUser"\] as string ?? "";#string toUser = (string)n["ToUser"];#
s#string toParty = n\["ToParty"\] as string ?? "";#string toParty = (string)n["ToParty"];#
