# 第 39 章 【综合实战】新增、修改、删除

## 这一章解决什么问题

上一章的管理页只能查。这一章加上维护功能：点「新增产品」打开表单，填好保存；点某一行的「修改」，把这一行的数据带进表单；点「删除」先确认再删。真实环境里还会遇到：浏览器校验拦不住的错误（编码填了几个空格）要显示后端返回的提示；网络慢时用户连点两次「保存」；要修改或删除的产品，已经被别人先删掉了。本章把这些都处理好。

本章是综合章，不引入新的 Web API。

## 开始之前

- 第 38 章的查询页（本章在它的基础上加功能，复制到 `wwwroot\ch39\`）。
- 第 16 章：事件委托；第 18 章：浏览器校验；第 27 章：POST / PUT / DELETE 和后端校验错误；第 31 章：`api()`。
- `Program.cs` 沿用第 36 章。打开 `http://localhost:5080/ch39/`。

---

## 39.1 要做的事

| 需求 | 做法 | 来自 |
|---|---|---|
| 新增和修改共用一个表单 | `editingId` 为 null 时 POST，否则 PUT | 第 27 章 |
| 必填、价格大于 0 先由浏览器检查 | `required`、`min` 属性，submit 只在通过时触发 | 第 18 章 |
| 后端的校验错误显示在对应字段旁边 | `error.errors` + `data-for` | 第 27、31 章 |
| 不属于某个字段的错误（数据已被删、网络错误） | 显示在表单的错误提示里 | 第 25 章 |
| 保存时防止连点 | 请求期间禁用「保存」 | 第 9、27 章 |
| 每一行的修改、删除按钮 | 事件委托 + `data-action` + `data-id` | 第 16 章 |
| 删除前确认 | `confirm` | 第 27 章 |
| 别人已经删掉了（404） | 提示后照样刷新列表 | 第 25 章 |
| 保存、删除后列表要更新，并保持当前的查询条件 | 再调一次 `load()`，它按网址里的条件查 | 第 37、38 章 |

### 🖼 图解

```mermaid
graph TB
  A["点「新增」或某行的「修改」"] --> B["openEditor：填表单<br/>editingId = null 或这一行的 id"]
  B --> C["点「保存」：浏览器校验通过"]
  C --> D["POST 或 PUT，保存期间禁用按钮"]
  D -- 成功 --> E["关闭表单，提示已保存<br/>load() 按当前条件刷新列表"]
  D -- 失败 --> F["字段错误显示在字段旁<br/>其他错误显示在表单里"]
```

---

## 39.2 完整代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch39\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>产品价格管理</title>
  <link rel="stylesheet" href="/ch39/style.css">
  <script type="module" src="/ch39/app.js"></script>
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
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch39\style.css */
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
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch39\app.js
// 在第 38 章的基础上增加：新增、修改、删除。第 38 章已有的部分注释从简
import { api } from '/js/api.js';

const searchForm = document.querySelector('#search');
const editForm = document.querySelector('#edit');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const message = document.querySelector('#message');
const errorBox = document.querySelector('#error');
const names = ['keyword', 'category', 'minPrice'];

let products = [];          // 当前列表的数据，修改时从这里取出原值
let editingId = null;       // null：新增；数字：正在修改这个 id

// ---------- 查询（第 38 章） ----------
function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    searchForm.elements[name].value = params.get(name) ?? '';
  }
}

function urlFromForm() {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = searchForm.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  const query = params.toString();
  return location.pathname + (query === '' ? '' : '?' + query);
}

function updateUrl(mode) {
  const url = urlFromForm();
  if (url === location.pathname + location.search) {
    return;
  }
  history[mode === 'push' ? 'pushState' : 'replaceState'](null, '', url);
  load();
}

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

let controller = null;
async function load() {
  controller?.abort();
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';
  try {
    products = await api('/api/products' + location.search, { signal: controller.signal });
    renderRows();
    status.textContent = '共 ' + products.length + ' 种产品';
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

// ---------- 新增 / 修改（第 18、27 章） ----------
function showErrors(errors, formError = '') {
  for (const span of editForm.querySelectorAll('.error[data-for]')) {
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
  // 不属于某个字段的错误（网络错误、数据已被删除等）显示在保存按钮上方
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
  editForm.elements.code.focus();          // 打开后光标直接放在第一个输入框
}

function closeEditor() {
  editForm.hidden = true;
  editingId = null;
}

editForm.addEventListener('submit', async (event) => {
  // 浏览器校验（required、min）通过了才会走到这里（第 18 章）
  event.preventDefault();
  const data = Object.fromEntries(new FormData(editForm));
  const body = { ...data, price: Number(data.price) };
  const saveBtn = document.querySelector('#save');
  saveBtn.disabled = true;                 // 防止连点提交两次
  try {
    const saved = editingId === null
      ? await api('/api/products', { method: 'POST', body: body })
      : await api('/api/products/' + editingId, { method: 'PUT', body: body });
    closeEditor();
    message.textContent = '已保存：' + saved.code + ' ' + saved.name;
    await load();
  } catch (error) {
    // 后端校验失败时逐项显示在字段旁边；其他错误显示在表单的错误提示里
    const hasFieldErrors = Object.keys(error.errors).length > 0;
    showErrors(error.errors, hasFieldErrors ? '' : error.message);
    message.textContent = '';
  } finally {
    saveBtn.disabled = false;
  }
});

document.querySelector('#add').addEventListener('click', () => openEditor(null));
document.querySelector('#cancel').addEventListener('click', closeEditor);

// ---------- 修改 / 删除按钮：事件委托（第 16 章） ----------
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
    // 404：别人已经删掉了，同样刷新列表
    message.textContent = error.status === 404 ? '「' + product.name + '」已被删除' : '删除失败：' + error.message;
  }
  if (editingId === id) {
    closeEditor();                         // 正在修改的产品被删了，关掉表单
  }
  await load();
});

// ---------- 查询相关的事件（第 38 章） ----------
searchForm.addEventListener('submit', (event) => {
  event.preventDefault();
  updateUrl('push');
});
searchForm.elements.category.addEventListener('change', () => updateUrl('push'));
let timer = null;
searchForm.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => updateUrl('replace'), 300);
});
document.querySelector('#clear').addEventListener('click', () => {
  searchForm.reset();
  updateUrl('push');
});
document.querySelector('#retry').addEventListener('click', load);
window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

fillFormFromUrl();
load();
```

和第 38 章相比新增的部分：

| 代码 | 作用 |
|---|---|
| `products` 变量 | 保存当前列表的数据，点「修改」时用 id 从这里取出原值填进表单 |
| `openEditor(product)` | 传产品是修改，传 null 是新增；`product?.id ?? null` 用了第 6 章的 `?.` 和 `??` |
| `editForm.elements.code.focus()` | 让第一个输入框获得焦点（第 14 章的焦点），用户可以直接开始输入 |
| `showErrors(errors, formError)` | 字段错误放进各自的 `data-for`，其余的放进 `#formError`；第二个参数 `= ''` 是默认值 |
| `editingId === null ? await api(...POST) : await api(...PUT)` | 条件表达式里也可以写 await |
| 删除的 catch | 404 视为「已经没有了」，也刷新列表 |

---

## 39.3 🔍 拆解运行结果

### 新增

点「新增产品」，实测表单出现，标题「新增产品」，光标在「编码」框里。

| 操作 | 实测结果 |
|---|---|
| 什么都不填点「保存」 | 浏览器拦下，编码框提示 `Please fill out this field.`（英文环境），没有发请求 |
| 编码填三个空格，其余填 彩超 E / 主机 / 260000，点「保存」 | `required` 认为三个空格算填了，请求发到后端；后端返回 400，编码旁显示 `编码必填`，表单不关闭 |
| 编码改成 H009，点「保存」（测试时让请求慢 0.5 秒） | 请求期间「保存」按钮禁用；完成后表单关闭，显示 `已保存：H009 彩超 E`，列表多了第 6 行 |

![后端校验错误](images/ch39-01-后端校验错误.png)

这说明**前后端都要校验**：浏览器校验让常见的错误马上被发现，后端校验兜住所有绕过前端的情况（这里是空格）。

### 修改

点「探头 A」的「修改」，实测标题变成 `修改产品 P001`，四个框依次是 `P001`、`探头 A`、`探头`、`3800`。价格改成 3650，保存：实测显示 `已保存：P001 探头 A`，列表里探头 A 变成 3,650。

![修改后的列表](images/ch39-02-修改后.png)

### 删除

点「耗材 C」的「删除」，弹出 `确定删除「耗材 C」吗？删除后不能恢复。`（实测对话框文字）：

| 选择 | 实测结果 |
|---|---|
| 取消 | 列表不变 |
| 确定 | 显示 `已删除：耗材 C`，列表少了一行 |

### 别人先删掉了

模拟两个人同时操作：先用接口在后台删掉「探头 D」，页面上还显示着它，再点它的「删除」并确定。实测显示 `「探头 D」已被删除`，列表刷新后它不见了。

再模拟：点「穿刺架 #2」的「修改」打开表单，此时后台把它删了，改价格后点「保存」。实测表单里显示 `找不到要操作的数据，可能已被删除`（在保存按钮上方，不在某个字段旁边），表单没有关闭。

### 保持查询条件

分类选「主机」，列表只剩主机类的两条（主机 B、彩超 E）。在这个状态下新增或修改后，`load()` 仍然按网址里的 `?category=主机` 查询，用户不会突然看到全部数据。

---

## 39.4 什么时候不该照搬本章的写法

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 两个人同时修改同一个产品 | 后保存的会覆盖先保存的，前一个人的修改悄悄丢了 | 后端加版本号或修改时间，保存时比对，不一致返回 409 冲突（本教程不展开） |
| 删除重要数据 | `confirm` 很容易被习惯性点掉 | 让用户输入产品编码确认，或做「回收站」 |
| 表单很长，字段很多 | 都写在一个页面上很拥挤 | 单独的编辑页（第 35 章的 assign 跳过去，保存后 replace 回来） |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 修改保存后，变成了新增一条 | `editingId` 没有设置或被清掉了 | 打开表单时设好 `editingId`，关闭时才清空 |
| 新增时表单里还留着上次修改的值和错误提示 | 打开表单时没有重置 | `openEditor` 里 `reset()` 并清空错误 |
| 只输入空格也通过了浏览器校验 | `required` 不检查空白（实测） | 后端用 `IsNullOrWhiteSpace` 校验，前端显示后端返回的错误 |
| 网络慢时连点两次保存，新增了两条 | 请求期间按钮可用 | 保存期间 `disabled` |
| 「数据已被删除」显示在某个字段旁边，用户以为是这个字段填错了 | 没有区分字段错误和其他错误 | 没有字段错误时显示在表单级的提示里（本章做法） |
| 保存后列表显示了全部数据，筛选条件丢了 | 刷新列表时没有带条件 | `load()` 统一按 `location.search` 查 |

## 🎯 动手练习

复制 `index.html` 和 `app.js` 到 `answers\` 下（index.html 里的脚本路径改成 `/ch39/answers/app.js`），在 answers 的 app.js 上完成：

**练习 1：复制产品**

每一行多一个「复制」按钮：打开编辑表单，填入这一行的名称、分类、价格，**编码清空**，标题显示「新增产品（复制自 原编码）」，保存时按新增处理。

**练习 2：按 Esc 关闭表单**

表单打开时按 Esc 键关闭它。

验收标准：点「主机 B」的「复制」，标题为 `新增产品（复制自 H001）`，四个框为 `（空）|主机 B|主机|52000`；编码填 H010、名称改成「主机 B2」保存后，显示 `已保存：H010 主机 B2`，列表多一行；点「新增产品」后按 Esc，表单隐藏。

卡住了看文末参考答案。

## 📌 一句话总结

新增修改共用表单，前后端都校验，保存时禁用按钮，删除先确认，处理好 404，刷新列表保持条件。

## 下一章

最后一章：产品多了要分页，每页几条由用户自己设，下次打开还记得；打开页面时没带任何条件，就恢复上次的查询。第 40 章把后端分页、localStorage 和网址三者结合起来。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

`answers\index.html` 与 `index.html` 只差脚本路径和标题：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch39\answers\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>产品价格管理（练习答案）</title>
  <link rel="stylesheet" href="/ch39/style.css">
  <script type="module" src="/ch39/answers/app.js"></script>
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
</body>
</html>
```

`answers\app.js` 在 `app.js` 的基础上改了 3 处，都用「练习」注释标出：

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch39\answers\app.js
// 练习答案：在 ch39/app.js 的基础上改了 3 处，都用“练习”注释标出
import { api } from '/js/api.js';

const searchForm = document.querySelector('#search');
const editForm = document.querySelector('#edit');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const message = document.querySelector('#message');
const errorBox = document.querySelector('#error');
const names = ['keyword', 'category', 'minPrice'];

let products = [];          // 当前列表的数据，修改时从这里取出原值
let editingId = null;       // null：新增；数字：正在修改这个 id

// ---------- 查询（第 38 章） ----------
function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    searchForm.elements[name].value = params.get(name) ?? '';
  }
}

function urlFromForm() {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = searchForm.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  const query = params.toString();
  return location.pathname + (query === '' ? '' : '?' + query);
}

function updateUrl(mode) {
  const url = urlFromForm();
  if (url === location.pathname + location.search) {
    return;
  }
  history[mode === 'push' ? 'pushState' : 'replaceState'](null, '', url);
  load();
}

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
  actions.append(button('修改', 'edit'), ' ', button('复制', 'copy'), ' ', button('删除', 'delete'));   // 练习 1：多一个复制按钮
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

let controller = null;
async function load() {
  controller?.abort();
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';
  try {
    products = await api('/api/products' + location.search, { signal: controller.signal });
    renderRows();
    status.textContent = '共 ' + products.length + ' 种产品';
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

// ---------- 新增 / 修改（第 18、27 章） ----------
function showErrors(errors, formError = '') {
  for (const span of editForm.querySelectorAll('.error[data-for]')) {
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
  // 不属于某个字段的错误（网络错误、数据已被删除等）显示在保存按钮上方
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
  editForm.elements.code.focus();          // 打开后光标直接放在第一个输入框
}

function closeEditor() {
  editForm.hidden = true;
  editingId = null;
}

editForm.addEventListener('submit', async (event) => {
  // 浏览器校验（required、min）通过了才会走到这里（第 18 章）
  event.preventDefault();
  const data = Object.fromEntries(new FormData(editForm));
  const body = { ...data, price: Number(data.price) };
  const saveBtn = document.querySelector('#save');
  saveBtn.disabled = true;                 // 防止连点提交两次
  try {
    const saved = editingId === null
      ? await api('/api/products', { method: 'POST', body: body })
      : await api('/api/products/' + editingId, { method: 'PUT', body: body });
    closeEditor();
    message.textContent = '已保存：' + saved.code + ' ' + saved.name;
    await load();
  } catch (error) {
    // 后端校验失败时逐项显示在字段旁边；其他错误显示在表单的错误提示里
    const hasFieldErrors = Object.keys(error.errors).length > 0;
    showErrors(error.errors, hasFieldErrors ? '' : error.message);
    message.textContent = '';
  } finally {
    saveBtn.disabled = false;
  }
});

document.querySelector('#add').addEventListener('click', () => openEditor(null));
document.querySelector('#cancel').addEventListener('click', closeEditor);

// ---------- 修改 / 删除按钮：事件委托（第 16 章） ----------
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

  // 练习 1：复制。用这个产品的数据填表单，但按“新增”保存，编码清空让用户重新填
  if (btn.dataset.action === 'copy') {
    openEditor(product);
    editingId = null;
    document.querySelector('#editTitle').textContent = '新增产品（复制自 ' + product.code + '）';
    editForm.elements.code.value = '';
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
    // 404：别人已经删掉了，同样刷新列表
    message.textContent = error.status === 404 ? '「' + product.name + '」已被删除' : '删除失败：' + error.message;
  }
  if (editingId === id) {
    closeEditor();                         // 正在修改的产品被删了，关掉表单
  }
  await load();
});

// ---------- 查询相关的事件（第 38 章） ----------
searchForm.addEventListener('submit', (event) => {
  event.preventDefault();
  updateUrl('push');
});
searchForm.elements.category.addEventListener('change', () => updateUrl('push'));
let timer = null;
searchForm.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => updateUrl('replace'), 300);
});
document.querySelector('#clear').addEventListener('click', () => {
  searchForm.reset();
  updateUrl('push');
});
document.querySelector('#retry').addEventListener('click', load);
window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

// 练习 2：按 Esc 关闭编辑表单
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape' && !editForm.hidden) {
    closeEditor();
  }
});

fillFormFromUrl();
load();
```

思路：

- 练习 1：复制就是「用已有数据填表单的新增」。先调用 `openEditor(product)` 填好所有字段，再把 `editingId` 改回 `null`，保存时就走 POST；编码必须唯一，所以清空让用户重新填。
- 练习 2：在 document 上监听 keydown，表单开着且按的是 Escape 时关闭（第 14 章）。

实测：点主机 B 的「复制」，标题 `新增产品（复制自 H001）`，四个框为空、`主机 B`、`主机`、`52000`；填 H010 和「主机 B2」保存后显示 `已保存：H010 主机 B2`，列表多一行；点「新增产品」后按 Esc，表单隐藏。
