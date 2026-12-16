/^    count++;/a\
    // 改坏：reader 还开着，用同一个连接再执行一条 UPDATE\
    using var up = new SqlCommand("UPDATE dbo.WeComAppChat SET ChatName = ChatName WHERE ChatId = @ChatId", conn);\
    up.Parameters.AddWithValue("@ChatId", chatId);\
    up.ExecuteNonQuery();
