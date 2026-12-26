#!/usr/bin/env python3
# 第 36 章示意图：检查并收回已经共享出去的文件
from mk import write

write('ch36-01-逐个文件检查的四个问题', '''<div class="row-flex" style="width:880px">
<div class="card" style="flex:1"><h5><span class="badge b">1</span> 共享给了谁？</h5><div class="small">人员页：每个人还需要吗？有没有离职的、外部的？</div></div>
<div class="card" style="flex:1"><h5><span class="badge b">2</span> 用的什么链接？</h5><div class="small">链接页：有没有「任何人」链接？有没有过期的？</div></div>
<div class="card" style="flex:1"><h5><span class="badge b">3</span> 权限对不对？</h5><div class="small">只要看的人是不是给了「可以编辑」？</div></div>
<div class="card" style="flex:1"><h5><span class="badge b">4</span> 里面有没有不该给的？</h5><div class="small">共享的是文件夹时：最近放进去的文件可以给这些人看吗？</div></div>
</div>''', ui=False)

write('ch36-02-检查记录表', '''<table class="grid" style="width:880px;background:#fff">
<tr><th>文件或文件夹</th><th>共享给</th><th>链接</th><th>检查结果</th><th>处理</th></tr>
<tr><td>2026年客户名单.xlsx</td><td>李四（编辑）、王五（查看）</td><td style="color:#c50f1f">任何人（查看）</td><td>任何人链接不需要</td><td>已删除链接 12/31</td></tr>
<tr><td>报价（文件夹）</td><td>李四（编辑）、赵六（编辑）</td><td>无</td><td>赵六已离职</td><td>已删除赵六 12/31</td></tr>
<tr><td>产品介绍.docx</td><td>liu@kehu.example（查看，外部）</td><td>特定人员</td><td>项目已结束</td><td>已停止共享 12/31</td></tr>
<tr><td>周报（文件夹）</td><td>王五（查看）</td><td>无</td><td>正常</td><td>保持</td></tr>
</table><div class="small" style="margin-top:6px">可以在 Excel 里建一张这样的表，每月检查时填一行一个文件（示例）。</div>''', ui=False)
