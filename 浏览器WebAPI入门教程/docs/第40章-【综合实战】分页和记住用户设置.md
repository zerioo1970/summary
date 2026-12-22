# 第 40 章 【综合实战】分页和记住用户设置

## 这一章解决什么问题

管理页现在一次查出所有符合条件的产品。真实系统里产品有几千条，一次全部查出来既慢又没法看。这一章加上**分页**：由后端只返回这一页的数据和总条数，页面显示页码和翻页按钮。同时，每页显示几条是用户个人的习惯，要**记住**；用户第二天打开页面时，如果没有带任何条件，就**恢复他上次的查询**。

这一章要把三种保存状态的地方用对：**网址**、**localStorage**、**内存变量**。它是全书的最后一章，不引入新的 Web API。

## 开始之前

- 第 39 章的管理页（本章在它的基础上加功能，复制到 `wwwroot\ch40\`）。
- 第 33 章：`wwwroot\js\storage.js` 的 `saveJson` / `loadJson`；第 37 章：页码放进网址。
- 本章要**改 `Program.cs`**，加一个分页接口。改完重启网站。打开 `http://localhost:5080/ch40/`。

---

## 40.1 三种状态放在哪里

| 状态 | 放在哪 | 原因 |
|---|---|---|
| 查询条件、当前页码 | **网址** | 刷新、分享链接、后退都要保持（第 37 章） |
| 每页条数 | **localStorage** | 个人习惯，不随链接分享给别人（第 32、33 章） |
| 上次的查询条件 | **localStorage** | 下次没带条件打开时用来恢复 |
| 当前页的数据、正在修改的 id、总页数 | **内存变量** | 每次都从后端查，不需要保存 |

### 🖼 图解

```mermaid
graph TB
  A["打开页面"] --> B{"网址里有条件吗？"}
  B -- 没有 --> C["从 localStorage 取出上次的条件<br/>replaceState 写进网址"]
  B -- 有 --> D["按网址里的条件"]
  C --> D
  D --> E["load()：条件 + page 来自网址<br/>pageSize 来自 localStorage"]
  E --> F["GET /api/products/paged<br/>返回这一页的 items 和 total"]
  F --> G["渲染表格和页码<br/>把这次的条件存进 localStorage"]
```

---

## 40.2 后端：分页接口

在 `Program.cs` 里加一个接口（完整文件见 `code\ch40\Program.cs`，只比第 36 章多下面这一段，放在 `/api/products/{id:int}` 接口的前面）：

```csharp
// GET /api/products/paged?category=探头&page=2&pageSize=3（第 40 章）：分页查询
// 返回 { items: 这一页的产品, total: 符合条件的总条数, page, pageSize }
app.MapGet("/api/products/paged", (string? keyword, string? category, decimal? minPrice, int? page, int? pageSize) =>
{
    var size = Math.Clamp(pageSize ?? 10, 1, 50);      // 每页 1～50 条，防止一次要太多
    var result = products.AsEnumerable();
    if (!string.IsNullOrEmpty(keyword))
    {
        result = result.Where(p => p.Name.Contains(keyword));
    }
    if (!string.IsNullOrEmpty(category))
    {
        result = result.Where(p => p.Category == category);
    }
    if (minPrice is not null)
    {
        result = result.Where(p => p.Price >= minPrice);
    }
    var list = result.ToList();
    var current = Math.Max(page ?? 1, 1);
    var items = list.Skip((current - 1) * size).Take(size);
    return Results.Ok(new { items, total = list.Count, page = current, pageSize = size });
});
```

实测 `curl.exe "http://localhost:5080/api/products/paged?page=2&pageSize=2"`：

```json
{"items":[{"id":3,"code":"C001","name":"耗材 C","category":"耗材","price":120},{"id":4,"code":"P002","name":"探头 D","category":"探头","price":6500}],"total":5,"page":2,"pageSize":2}
```

`Skip((页码 - 1) × 每页条数)` 跳过前面几页，`Take(每页条数)` 取这一页，相当于 SQL 的 `OFFSET ... FETCH NEXT ...`。`pageSize=999` 时 `Math.Clamp` 把它限制成 50：**前端传来的数字不能全信**，后端要设上限。

---

## 40.3 完整代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch40\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>产品价格管理</title>
  <link rel="stylesheet" href="/ch40/style.css">
  <script type="module" src="/ch40/app.js"></script>
</head>
<body>
  <h1>产品价格管理</h1>

  <form id="search" class="toolbar">
    <input name="keyword" placeholder="名称（边输入边查询）" autocomplete="off">
    <select name="category">
      <option value="">全部分类</option>
      <option value="探头">探头</option>
      <option value="主机">主机</option>
      <option value="耗材">耗材</option>
      <option value="附件">附件</option>
    </select>
    <input name="minPrice" type="number" min="0" placeholder="最低价">
    <button>查询</button>
    <button type="button" id="clear">清空条件</button>
    <button type="button" id="add">新增产品</button>
    <label>每页
      <select id="pageSize">
        <option value="2">2 条</option>
        <option value="3">3 条</option>
        <option value="5">5 条</option>
        <option value="10">10 条</option>
      </select>
    </label>
  </form>

  <!-- 新增和修改共用这一个表单，平时隐藏 -->
  <form id="edit" class="panel" hidden>
    <h2 id="editTitle">新增产品</h2>
    <p><label>编码 <input name="code" required maxlength="20"></label> <span class="error" data-for="code"></span></p>
    <p><label>名称 <input name="name" required maxlength="50"></label> <span class="error" data-for="name"></span></p>
    <p>
      <label>分类
        <select name="category" required>
          <option value="">请选择</option>
          <option value="探头">探头</option>
          <option value="主机">主机</option>
          <option value="耗材">耗材</option>
          <option value="附件">附件</option>
        </select>
      </label>
      <span class="error" data-for="category"></span>
    </p>
    <p><label>价格 <input name="price" type="number" required min="0.01" step="0.01"></label> <span class="error" data-for="price"></span></p>
    <p id="formError" class="error"></p>
    <p>
      <button id="save">保存</button>
      <button type="button" id="cancel">取消</button>
    </p>
  </form>

  <p id="status" class="status"></p>
  <p id="message" class="message"></p>
  <p id="error" class="error" hidden>
    <span id="errorText"></span>
    <button type="button" id="retry">重试</button>
  </p>

  <table>
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th class="num">价格</th><th>操作</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>

  <p class="pager">
    <button type="button" id="prev">上一页</button>
    第 <span id="page"></span> / <span id="pages"></span> 页，共 <span id="total"></span> 条
    <button type="button" id="next">下一页</button>
  </p>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch40\style.css */
body { font-family: sans-serif; margin: 16px 24px; }
.toolbar { display: flex; gap: 8px; flex-wrap: wrap; }
table { border-collapse: collapse; margin-top: 8px; min-width: 620px; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }
th { background: #f3f5f8; }
.num { text-align: right; }
.status { color: #555; }
.error { color: #c00; }
.message { color: #137333; }
table.loading { opacity: 0.4; }
td.empty { text-align: center; color: #888; }
.panel { border: 1px solid #ccc; background: #fafafa; padding: 4px 16px; margin: 12px 0; max-width: 520px; }
.panel label { display: inline-block; min-width: 260px; }
.pager { margin-top: 8px; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch40\app.js
// 在第 39 章的基础上增加：后端分页、每页条数存进 localStorage、打开时恢复上次的查询条件
import { api } from '/js/api.js';
import { saveJson, loadJson } from '/js/storage.js';

const searchForm = document.querySelector('#search');
const editForm = document.querySelector('#edit');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const message = document.querySelector('#message');
const errorBox = document.querySelector('#error');
const pageSizeSelect = document.querySelector('#pageSize');
const names = ['keyword', 'category', 'minPrice'];

// 个人设置存在 localStorage，不放进网址（第 33、37 章）
const SETTINGS_KEY = 'ch40.settings';
const settings = loadJson(SETTINGS_KEY, { pageSize: 3, lastQuery: '' });

let products = [];
let editingId = null;
let pages = 1;

// ---------- 网址 ↔ 表单。网址里除了查询条件，还有页码 page ----------
function currentPage() {
  const page = Number(new URLSearchParams(location.search).get('page'));
  return Number.isInteger(page) && page >= 1 ? page : 1;
}

function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    searchForm.elements[name].value = params.get(name) ?? '';
  }
}

// 条件变了要回到第 1 页，所以默认不带页码；翻页时才传 page
function buildUrl(page) {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = searchForm.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  if (page > 1) {
    params.set('page', page);
  }
  const query = params.toString();
  return location.pathname + (query === '' ? '' : '?' + query);
}

function go(url, mode) {
  if (url === location.pathname + location.search) {
    return;
  }
  history[mode === 'push' ? 'pushState' : 'replaceState'](null, '', url);
  load();
}

// ---------- 渲染 ----------
function button(text, action) {
  const btn = document.createElement('button');
  btn.type = 'button';
  btn.textContent = text;
  btn.dataset.action = action;
  return btn;
}

function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;
  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }
  const price = document.createElement('td');
  price.className = 'num';
  price.textContent = product.price.toLocaleString('zh-CN');
  const actions = document.createElement('td');
  actions.append(button('修改', 'edit'), ' ', button('删除', 'delete'));
  tr.append(price, actions);
  return tr;
}

function renderRows() {
  if (products.length === 0) {
    const tr = document.createElement('tr');
    const td = document.createElement('td');
    td.colSpan = 5;
    td.className = 'empty';
    td.textContent = '没有符合条件的产品';
    tr.append(td);
    tbody.replaceChildren(tr);
    return;
  }
  tbody.replaceChildren(...products.map(createRow));
}

function renderPager(page, total) {
  pages = Math.max(Math.ceil(total / settings.pageSize), 1);
  document.querySelector('#page').textContent = page;
  document.querySelector('#pages').textContent = pages;
  document.querySelector('#total').textContent = total;
  document.querySelector('#prev').disabled = page <= 1;
  document.querySelector('#next').disabled = page >= pages;
}

// ---------- 加载：调用分页接口 ----------
let controller = null;
async function load() {
  controller?.abort();
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';

  // 记住这次的查询条件（不含页码），下次打开页面时恢复
  const params = new URLSearchParams(location.search);
  params.delete('page');
  settings.lastQuery = params.toString();
  saveJson(SETTINGS_KEY, settings);

  const page = currentPage();
  params.set('page', page);
  params.set('pageSize', settings.pageSize);
  try {
    const result = await api('/api/products/paged?' + params, { signal: controller.signal });
    // 删除了最后一页的最后一条等情况：这一页已经没有数据了，退回到最后一页
    if (result.items.length === 0 && page > 1) {
      const last = Math.max(Math.ceil(result.total / settings.pageSize), 1);
      go(buildUrl(last), 'replace');
      return;
    }
    products = result.items;
    renderRows();
    renderPager(page, result.total);
    status.textContent = '';
  } catch (error) {
    if (error.name === 'AbortError') {
      return;
    }
    status.textContent = '';
    document.querySelector('#errorText').textContent = '加载失败：' + error.message;
    errorBox.hidden = false;
  } finally {
    if (!controller.signal.aborted) {
      table.classList.remove('loading');
    }
  }
}

// ---------- 新增 / 修改 / 删除（和第 39 章相同） ----------
function showErrors(errors, formError = '') {
  for (const span of editForm.querySelectorAll('.error[data-for]')) {
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
  document.querySelector('#formError').textContent = formError;
}

function openEditor(product) {
  editingId = product?.id ?? null;
  editForm.reset();
  showErrors({});
  document.querySelector('#editTitle').textContent = product ? '修改产品 ' + product.code : '新增产品';
  if (product) {
    for (const name of ['code', 'name', 'category', 'price']) {
      editForm.elements[name].value = product[name];
    }
  }
  editForm.hidden = false;
  editForm.elements.code.focus();
}

function closeEditor() {
  editForm.hidden = true;
  editingId = null;
}

editForm.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = Object.fromEntries(new FormData(editForm));
  const body = { ...data, price: Number(data.price) };
  const saveBtn = document.querySelector('#save');
  saveBtn.disabled = true;
  try {
    const saved = editingId === null
      ? await api('/api/products', { method: 'POST', body: body })
      : await api('/api/products/' + editingId, { method: 'PUT', body: body });
    closeEditor();
    message.textContent = '已保存：' + saved.code + ' ' + saved.name;
    await load();
  } catch (error) {
    const hasFieldErrors = Object.keys(error.errors).length > 0;
    showErrors(error.errors, hasFieldErrors ? '' : error.message);
    message.textContent = '';
  } finally {
    saveBtn.disabled = false;
  }
});

document.querySelector('#add').addEventListener('click', () => openEditor(null));
document.querySelector('#cancel').addEventListener('click', closeEditor);

tbody.addEventListener('click', async (event) => {
  const btn = event.target.closest('button[data-action]');
  if (btn === null) {
    return;
  }
  const id = Number(btn.closest('tr').dataset.id);
  const product = products.find((p) => p.id === id);
  if (btn.dataset.action === 'edit') {
    openEditor(product);
    return;
  }
  if (!confirm('确定删除「' + product.name + '」吗？删除后不能恢复。')) {
    return;
  }
  btn.disabled = true;
  try {
    await api('/api/products/' + id, { method: 'DELETE' });
    message.textContent = '已删除：' + product.name;
  } catch (error) {
    message.textContent = error.status === 404 ? '「' + product.name + '」已被删除' : '删除失败：' + error.message;
  }
  if (editingId === id) {
    closeEditor();
  }
  await load();
});

// ---------- 查询、翻页、每页条数 ----------
searchForm.addEventListener('submit', (event) => {
  event.preventDefault();
  go(buildUrl(1), 'push');
});
searchForm.elements.category.addEventListener('change', () => go(buildUrl(1), 'push'));
let timer = null;
searchForm.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => go(buildUrl(1), 'replace'), 300);
});
document.querySelector('#clear').addEventListener('click', () => {
  searchForm.reset();
  go(buildUrl(1), 'push');
});
document.querySelector('#retry').addEventListener('click', load);

// 翻页：条件不变，只改页码
document.querySelector('#prev').addEventListener('click', () => go(buildUrl(currentPage() - 1), 'push'));
document.querySelector('#next').addEventListener('click', () => go(buildUrl(currentPage() + 1), 'push'));

// 每页条数：存进设置，回到第 1 页重新查
pageSizeSelect.value = settings.pageSize;
pageSizeSelect.addEventListener('change', () => {
  settings.pageSize = Number(pageSizeSelect.value);
  saveJson(SETTINGS_KEY, settings);
  const url = buildUrl(1);
  if (url === location.pathname + location.search) {
    load();                                  // 本来就在第 1 页，网址不变，直接重新查
  } else {
    go(url, 'replace');
  }
});

window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

// ---------- 打开页面 ----------
// 网址里没有任何条件、上次有保存的条件时，恢复上次的条件（用 replace，不多一条历史记录）
if (location.search === '' && settings.lastQuery !== '') {
  history.replaceState(null, '', location.pathname + '?' + settings.lastQuery);
}
fillFormFromUrl();
load();
```

和第 39 章相比改动的地方：

| 代码 | 作用 |
|---|---|
| `settings = loadJson(SETTINGS_KEY, { pageSize: 3, lastQuery: '' })` | 读出个人设置，没有时用默认值（第 33 章） |
| `currentPage()` | 页码从网址读，不合法时为 1（第 37 章练习） |
| `buildUrl(page)` | 表单条件 + 页码 → 网址。查询条件变化时传 1，第 1 页不写进网址 |
| `go(url, mode)` | 网址没变就不做任何事；否则 push 或 replace，再 load |
| `load()` 开头 | 把这次的条件（去掉页码）存进 `settings.lastQuery` |
| `load()` 里的 `items.length === 0 && page > 1` | 这一页已经没有数据了（删掉了最后一页的最后一条，或者网址里的页码太大），退回最后一页 |
| `renderPager` | 用 `total` 算总页数，第 1 页禁用「上一页」，最后一页禁用「下一页」 |
| 每页条数的 change | 存进设置，回到第 1 页 |
| 文件最后 | 网址里没有条件、且有上次的条件时，用 replaceState 写进网址 |

---

## 40.4 🔍 拆解运行结果

清空 localStorage 后打开（第一次使用），实测：

| 操作 | 地址 | 表格 | 页码 |
|---|---|---|---|
| 打开（默认每页 3 条） | `/ch40/` | 探头 A、主机 B、耗材 C | 第 1 / 2 页，共 5 条；「上一页」禁用 |
| 点「下一页」 | `/ch40/?page=2` | 探头 D、穿刺架 #2 | 第 2 / 2 页；「下一页」禁用 |
| 按后退 | `/ch40/` | 第 1 页 | 第 1 / 2 页 |
| 每页改成 2 条 | `/ch40/` | 探头 A、主机 B | 第 1 / 3 页；localStorage 里是 `{"pageSize":2,"lastQuery":""}` |
| 点两次「下一页」 | `/ch40/?page=3` | 穿刺架 #2 | 第 3 / 3 页 |

![第 1 页](images/ch40-01-第1页.png)

![每页 2 条的第 3 页](images/ch40-02-每页2条第3页.png)

### 删除最后一页的最后一条

在第 3 页（只有穿刺架 #2）删除它，实测：提示 `已删除：穿刺架 #2`，地址自动变成 `/ch40/?page=2`，显示「耗材 C、探头 D」，第 2 / 2 页，共 4 条。如果不处理这种情况，页面会停在一个空的第 3 页。

### 条件变化回到第 1 页

在第 2 页时把分类改成「探头」，实测地址是 `/ch40/?category=探头`（没有 page），第 1 / 1 页，共 2 条。条件变了还停在第 2 页，可能那一页根本没有数据。

### 记住上次的查询

关掉这个标签页，重新打开 `http://localhost:5080/ch40/`（不带任何条件）。实测地址自动变成 `/ch40/?category=探头`，每页仍是 2 条，`history.length` 没有增加（用的是 replaceState）。

| 打开方式 | 实测结果 |
|---|---|
| 不带条件打开 | 恢复上次的条件 `?category=探头` |
| 打开同事发来的链接 `/ch40/?category=主机` | 按链接的条件显示主机 B，**不被**上次的条件覆盖 |
| 点「清空条件」后关掉，再打开 | 地址 `/ch40/`，显示全部；lastQuery 是空的，不恢复 |
| 打开 `/ch40/?page=abc` | 当成第 1 页 |
| 打开 `/ch40/?page=9`（只有 2 页） | 自动退回 `/ch40/?page=2` |

> 「关掉标签页再打开」在测试中是关闭页面后在同一个浏览器环境里新开页面；关掉整个浏览器再打开未实机验证，localStorage 的设计就是此时仍然保留（第 32 章）。

---

## 40.5 回顾：这个页面用到了哪些 Web API

| 类别 | 用到的 API | 章 |
|---|---|---|
| DOM | `querySelector`、`createElement`、`append`、`replaceChildren`、`textContent`、`classList`、`hidden`、`dataset`、`closest`、`form.elements`、`focus` | 4–12 |
| 事件 | `addEventListener`、`submit`、`input`、`change`、`click`、`popstate`、`preventDefault`、事件委托 | 13–18 |
| 定时器与异步 | `setTimeout` / `clearTimeout`（防抖）、`async` / `await`、`try` / `catch` / `finally` | 20–22 |
| 网络 | `fetch`、`Response`、`URLSearchParams`、`FormData`、`AbortController`、`AbortSignal.timeout` | 23–31 |
| 存储 | `localStorage`、`JSON` | 32–33 |
| 网址 | `location`、`history.pushState` / `replaceState` | 35–37 |
| 其他 | `confirm`、模块 `import` / `export` | 3、27、31 |

没有用到任何第三方库。以后学 React、Vue 时会发现，它们替你做的主要是「数据变了自动更新 DOM」这一块（第 12 章的 render），其余的 fetch、URL、存储、事件，用的还是这些 Web API。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 删掉最后一页的最后一条后，页面停在一个空页 | 页码超出了总页数 | 返回空数据且页码 > 1 时退回最后一页（实测） |
| 改了查询条件，还停在第 5 页，显示没有数据 | 条件变化时没有回到第 1 页 | 条件变化时 `buildUrl(1)` |
| 同事打开你发的链接，看到的却是他自己上次的查询 | 恢复上次条件时覆盖了链接里的条件 | 只在网址里**没有**条件时才恢复（实测） |
| 每页条数放进了网址，同事打开时被你的习惯改掉了 | 个人设置不该随链接分享 | 放 localStorage |
| 后端被要求一次返回 100 万条 | 前端传的 pageSize 没有上限 | 后端 `Math.Clamp` 限制 |
| 恢复上次条件时，后退多出一条记录 | 用了 pushState | 用 replaceState（实测 history.length 不变） |

## 🎯 动手练习

复制 `index.html` 和 `app.js` 到 `answers\` 下（脚本路径改成 `/ch40/answers/app.js`），在 answers 的文件上完成：

**练习 1：跳到指定页**

页码旁边加一个数字输入框和「跳转」按钮，输入页码后跳过去；超出范围时限制在 1 到总页数之间。

**练习 2：恢复默认设置**

加一个「恢复默认设置」按钮：删除 localStorage 里的设置，回到没有任何条件的页面。

验收标准：每页 2 条时，输入 3 点「跳转」，到 `?page=3`、第 3 / 3 页；输入 99 点「跳转」，仍在第 3 页；分类选「探头」后点「恢复默认设置」，地址回到 `/ch40/answers/index.html`，每页恢复成 3 条，第 1 / 2 页。

卡住了看文末参考答案。

## 📌 一句话总结

条件和页码放网址，个人习惯放 localStorage，数据每次从后端分页查询。

## 全书结束

40 章到这里就全部学完了。日常开发里常用的 Web API 正文都讲到了；附录 A 简单介绍了其他「知道有就行、用到再查」的 API，附录 B 是速查表，附录 C 是常见报错对照。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

`answers\index.html` 在页码后面多了跳转框和「恢复默认设置」按钮：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch40\answers\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>产品价格管理（练习答案）</title>
  <link rel="stylesheet" href="/ch40/style.css">
  <script type="module" src="/ch40/answers/app.js"></script>
</head>
<body>
  <h1>产品价格管理</h1>

  <form id="search" class="toolbar">
    <input name="keyword" placeholder="名称（边输入边查询）" autocomplete="off">
    <select name="category">
      <option value="">全部分类</option>
      <option value="探头">探头</option>
      <option value="主机">主机</option>
      <option value="耗材">耗材</option>
      <option value="附件">附件</option>
    </select>
    <input name="minPrice" type="number" min="0" placeholder="最低价">
    <button>查询</button>
    <button type="button" id="clear">清空条件</button>
    <button type="button" id="add">新增产品</button>
    <label>每页
      <select id="pageSize">
        <option value="2">2 条</option>
        <option value="3">3 条</option>
        <option value="5">5 条</option>
        <option value="10">10 条</option>
      </select>
    </label>
  </form>

  <!-- 新增和修改共用这一个表单，平时隐藏 -->
  <form id="edit" class="panel" hidden>
    <h2 id="editTitle">新增产品</h2>
    <p><label>编码 <input name="code" required maxlength="20"></label> <span class="error" data-for="code"></span></p>
    <p><label>名称 <input name="name" required maxlength="50"></label> <span class="error" data-for="name"></span></p>
    <p>
      <label>分类
        <select name="category" required>
          <option value="">请选择</option>
          <option value="探头">探头</option>
          <option value="主机">主机</option>
          <option value="耗材">耗材</option>
          <option value="附件">附件</option>
        </select>
      </label>
      <span class="error" data-for="category"></span>
    </p>
    <p><label>价格 <input name="price" type="number" required min="0.01" step="0.01"></label> <span class="error" data-for="price"></span></p>
    <p id="formError" class="error"></p>
    <p>
      <button id="save">保存</button>
      <button type="button" id="cancel">取消</button>
    </p>
  </form>

  <p id="status" class="status"></p>
  <p id="message" class="message"></p>
  <p id="error" class="error" hidden>
    <span id="errorText"></span>
    <button type="button" id="retry">重试</button>
  </p>

  <table>
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th class="num">价格</th><th>操作</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>

  <p class="pager">
    <button type="button" id="prev">上一页</button>
    第 <span id="page"></span> / <span id="pages"></span> 页，共 <span id="total"></span> 条
    <button type="button" id="next">下一页</button>
    <!-- 练习 1：跳到指定页 -->
    跳到第 <input id="jump" type="number" min="1" size="3"> 页 <button type="button" id="go">跳转</button>
    <!-- 练习 2：恢复默认设置 -->
    <button type="button" id="resetSettings">恢复默认设置</button>
  </p>
</body>
</html>
```

`answers\app.js` 在 `app.js` 最后的「打开页面」之前加了两段：

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch40\answers\app.js
// 练习答案：在 ch40/app.js 的基础上，最后加了两段，都用“练习”注释标出
import { api } from '/js/api.js';
import { saveJson, loadJson } from '/js/storage.js';

const searchForm = document.querySelector('#search');
const editForm = document.querySelector('#edit');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const message = document.querySelector('#message');
const errorBox = document.querySelector('#error');
const pageSizeSelect = document.querySelector('#pageSize');
const names = ['keyword', 'category', 'minPrice'];

// 个人设置存在 localStorage，不放进网址（第 33、37 章）
const SETTINGS_KEY = 'ch40.settings';
const settings = loadJson(SETTINGS_KEY, { pageSize: 3, lastQuery: '' });

let products = [];
let editingId = null;
let pages = 1;

// ---------- 网址 ↔ 表单。网址里除了查询条件，还有页码 page ----------
function currentPage() {
  const page = Number(new URLSearchParams(location.search).get('page'));
  return Number.isInteger(page) && page >= 1 ? page : 1;
}

function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    searchForm.elements[name].value = params.get(name) ?? '';
  }
}

// 条件变了要回到第 1 页，所以默认不带页码；翻页时才传 page
function buildUrl(page) {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = searchForm.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  if (page > 1) {
    params.set('page', page);
  }
  const query = params.toString();
  return location.pathname + (query === '' ? '' : '?' + query);
}

function go(url, mode) {
  if (url === location.pathname + location.search) {
    return;
  }
  history[mode === 'push' ? 'pushState' : 'replaceState'](null, '', url);
  load();
}

// ---------- 渲染 ----------
function button(text, action) {
  const btn = document.createElement('button');
  btn.type = 'button';
  btn.textContent = text;
  btn.dataset.action = action;
  return btn;
}

function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;
  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }
  const price = document.createElement('td');
  price.className = 'num';
  price.textContent = product.price.toLocaleString('zh-CN');
  const actions = document.createElement('td');
  actions.append(button('修改', 'edit'), ' ', button('删除', 'delete'));
  tr.append(price, actions);
  return tr;
}

function renderRows() {
  if (products.length === 0) {
    const tr = document.createElement('tr');
    const td = document.createElement('td');
    td.colSpan = 5;
    td.className = 'empty';
    td.textContent = '没有符合条件的产品';
    tr.append(td);
    tbody.replaceChildren(tr);
    return;
  }
  tbody.replaceChildren(...products.map(createRow));
}

function renderPager(page, total) {
  pages = Math.max(Math.ceil(total / settings.pageSize), 1);
  document.querySelector('#page').textContent = page;
  document.querySelector('#pages').textContent = pages;
  document.querySelector('#total').textContent = total;
  document.querySelector('#prev').disabled = page <= 1;
  document.querySelector('#next').disabled = page >= pages;
}

// ---------- 加载：调用分页接口 ----------
let controller = null;
async function load() {
  controller?.abort();
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';

  // 记住这次的查询条件（不含页码），下次打开页面时恢复
  const params = new URLSearchParams(location.search);
  params.delete('page');
  settings.lastQuery = params.toString();
  saveJson(SETTINGS_KEY, settings);

  const page = currentPage();
  params.set('page', page);
  params.set('pageSize', settings.pageSize);
  try {
    const result = await api('/api/products/paged?' + params, { signal: controller.signal });
    // 删除了最后一页的最后一条等情况：这一页已经没有数据了，退回到最后一页
    if (result.items.length === 0 && page > 1) {
      const last = Math.max(Math.ceil(result.total / settings.pageSize), 1);
      go(buildUrl(last), 'replace');
      return;
    }
    products = result.items;
    renderRows();
    renderPager(page, result.total);
    status.textContent = '';
  } catch (error) {
    if (error.name === 'AbortError') {
      return;
    }
    status.textContent = '';
    document.querySelector('#errorText').textContent = '加载失败：' + error.message;
    errorBox.hidden = false;
  } finally {
    if (!controller.signal.aborted) {
      table.classList.remove('loading');
    }
  }
}

// ---------- 新增 / 修改 / 删除（和第 39 章相同） ----------
function showErrors(errors, formError = '') {
  for (const span of editForm.querySelectorAll('.error[data-for]')) {
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
  document.querySelector('#formError').textContent = formError;
}

function openEditor(product) {
  editingId = product?.id ?? null;
  editForm.reset();
  showErrors({});
  document.querySelector('#editTitle').textContent = product ? '修改产品 ' + product.code : '新增产品';
  if (product) {
    for (const name of ['code', 'name', 'category', 'price']) {
      editForm.elements[name].value = product[name];
    }
  }
  editForm.hidden = false;
  editForm.elements.code.focus();
}

function closeEditor() {
  editForm.hidden = true;
  editingId = null;
}

editForm.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = Object.fromEntries(new FormData(editForm));
  const body = { ...data, price: Number(data.price) };
  const saveBtn = document.querySelector('#save');
  saveBtn.disabled = true;
  try {
    const saved = editingId === null
      ? await api('/api/products', { method: 'POST', body: body })
      : await api('/api/products/' + editingId, { method: 'PUT', body: body });
    closeEditor();
    message.textContent = '已保存：' + saved.code + ' ' + saved.name;
    await load();
  } catch (error) {
    const hasFieldErrors = Object.keys(error.errors).length > 0;
    showErrors(error.errors, hasFieldErrors ? '' : error.message);
    message.textContent = '';
  } finally {
    saveBtn.disabled = false;
  }
});

document.querySelector('#add').addEventListener('click', () => openEditor(null));
document.querySelector('#cancel').addEventListener('click', closeEditor);

tbody.addEventListener('click', async (event) => {
  const btn = event.target.closest('button[data-action]');
  if (btn === null) {
    return;
  }
  const id = Number(btn.closest('tr').dataset.id);
  const product = products.find((p) => p.id === id);
  if (btn.dataset.action === 'edit') {
    openEditor(product);
    return;
  }
  if (!confirm('确定删除「' + product.name + '」吗？删除后不能恢复。')) {
    return;
  }
  btn.disabled = true;
  try {
    await api('/api/products/' + id, { method: 'DELETE' });
    message.textContent = '已删除：' + product.name;
  } catch (error) {
    message.textContent = error.status === 404 ? '「' + product.name + '」已被删除' : '删除失败：' + error.message;
  }
  if (editingId === id) {
    closeEditor();
  }
  await load();
});

// ---------- 查询、翻页、每页条数 ----------
searchForm.addEventListener('submit', (event) => {
  event.preventDefault();
  go(buildUrl(1), 'push');
});
searchForm.elements.category.addEventListener('change', () => go(buildUrl(1), 'push'));
let timer = null;
searchForm.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => go(buildUrl(1), 'replace'), 300);
});
document.querySelector('#clear').addEventListener('click', () => {
  searchForm.reset();
  go(buildUrl(1), 'push');
});
document.querySelector('#retry').addEventListener('click', load);

// 翻页：条件不变，只改页码
document.querySelector('#prev').addEventListener('click', () => go(buildUrl(currentPage() - 1), 'push'));
document.querySelector('#next').addEventListener('click', () => go(buildUrl(currentPage() + 1), 'push'));

// 每页条数：存进设置，回到第 1 页重新查
pageSizeSelect.value = settings.pageSize;
pageSizeSelect.addEventListener('change', () => {
  settings.pageSize = Number(pageSizeSelect.value);
  saveJson(SETTINGS_KEY, settings);
  const url = buildUrl(1);
  if (url === location.pathname + location.search) {
    load();                                  // 本来就在第 1 页，网址不变，直接重新查
  } else {
    go(url, 'replace');
  }
});

window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

// 练习 1：跳到指定页。超出范围时限制在 1～总页数之间
document.querySelector('#go').addEventListener('click', () => {
  const target = Number(document.querySelector('#jump').value);
  if (!Number.isInteger(target)) {
    return;
  }
  go(buildUrl(Math.min(Math.max(target, 1), pages)), 'push');
});

// 练习 2：恢复默认设置。删掉 localStorage 里的设置，回到没有条件的第 1 页再重新加载页面
document.querySelector('#resetSettings').addEventListener('click', () => {
  localStorage.removeItem(SETTINGS_KEY);
  location.replace(location.pathname);
});

// ---------- 打开页面 ----------
// 网址里没有任何条件、上次有保存的条件时，恢复上次的条件（用 replace，不多一条历史记录）
if (location.search === '' && settings.lastQuery !== '') {
  history.replaceState(null, '', location.pathname + '?' + settings.lastQuery);
}
fillFormFromUrl();
load();
```

思路：

- 练习 1：`Math.min(Math.max(目标, 1), 总页数)` 把数字限制在范围内；`pages` 是上一次 `renderPager` 算出来的总页数。跳转和翻页一样用 `buildUrl` + `go`。
- 练习 2：设置在 localStorage 里，`removeItem` 删掉后，`location.replace(location.pathname)` 重新加载一个没有查询字符串的页面；重新加载时 `loadJson` 拿不到设置，用的就是默认值。

实测：每页 2 条时输入 3 跳转到 `?page=3`、`第 3 / 3 页`；输入 99 仍是 `?page=3`；分类选「探头」后点「恢复默认设置」，地址为 `/ch40/answers/index.html`，每页 `3` 条，`第 1 / 2 页，共 5 条`，localStorage 里是重新保存的 `{"pageSize":3,"lastQuery":""}`。
