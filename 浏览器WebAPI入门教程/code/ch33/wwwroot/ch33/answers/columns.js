// D:\webapi-study\WebApiStudy\wwwroot\ch33\answers\columns.js
import { saveJson, loadJson } from '/js/storage.js';

const KEY = 'ch33.columns';
const all = [
  { name: 'code', title: '编码' },
  { name: 'name', title: '名称' },
  { name: 'category', title: '分类' },
  { name: 'price', title: '价格' },
];
const sample = { code: 'P001', name: '探头 A', category: '探头', price: 3800 };

// 练习 1：设置是一个对象，每一列显示还是隐藏
const settings = loadJson(KEY, { code: true, name: true, category: true, price: true });

function render() {
  const visible = all.filter((c) => settings[c.name]);
  document.querySelector('#head').replaceChildren(...visible.map((c) => {
    const th = document.createElement('th');
    th.textContent = c.title;
    return th;
  }));
  document.querySelector('#row').replaceChildren(...visible.map((c) => {
    const td = document.createElement('td');
    td.textContent = sample[c.name];
    return td;
  }));
}

const checks = document.querySelector('#checks');
for (const c of all) {
  const label = document.createElement('label');
  const box = document.createElement('input');
  box.type = 'checkbox';
  box.checked = settings[c.name];
  box.addEventListener('change', () => {
    settings[c.name] = box.checked;
    saveJson(KEY, settings);
    render();
  });
  label.append(box, c.title, ' ');
  checks.append(label);
}
render();
