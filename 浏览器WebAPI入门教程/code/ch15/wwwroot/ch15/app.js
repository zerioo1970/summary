// D:\webapi-study\WebApiStudy\wwwroot\ch15\app.js
const log = document.querySelector('#log');

// 用元素的 id 做名字，方便在记录里看出是谁
function nameOf(element) {
  return element === document ? 'document' : element.tagName.toLowerCase() + '#' + element.id;
}

function record(event) {
  const li = document.createElement('li');
  li.textContent = '经过 ' + nameOf(event.currentTarget) + '，target 是 ' + nameOf(event.target);
  log.append(li);
}

// 从里到外，每一层都监听 click，看事件依次经过谁
for (const selector of ['#icon', '#btn', '#cell', '#row', '#table', '#card']) {
  document.querySelector(selector).addEventListener('click', record);
}
document.addEventListener('click', record);

// 每次点击前清空记录：capture: true 让它在“往下走”的阶段最先运行
document.addEventListener('click', () => {
  log.replaceChildren();
}, { capture: true });
