sed -i 's/!codes.TryRemove(code, out var c)/!codes.TryGetValue(code, out var c)/' Program.cs
