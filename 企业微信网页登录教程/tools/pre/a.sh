python3 - <<'P'
s=open('Program.cs').read()
s=s.replace('builder.Services.ConfigureHttpJsonOptions(options =>\n    options.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));\n','')
open('Program.cs','w').write(s)
P
